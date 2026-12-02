using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

// Regression tests for the final-review findings.
public class FactionReviewFixTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private IEnumerable<PersonDto> PersonPayloadsToPlayers(int since, Guid gameId) =>
        factory.Hub.Sends.Skip(since)
            .Where(s => s.Target == $"group:game:{gameId}:players" && s.Method is "PersonUpdated" or "PersonAdded")
            .Select(s => (PersonDto)s.Args[0]!);

    [Fact]
    public async Task PersonUpdatedToPlayers_HasNoHiddenFactionBadge()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var hive = await CreateAsync(gm, gameId, "The Hive", hidden: true);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await gm.PostAsync(Url(gameId, $"/{hive.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();

        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();
        (await gm.PostAsync($"/api/games/{gameId}/people/{rook}/image", Jpeg())).EnsureSuccessStatusCode();

        var payloads = PersonPayloadsToPlayers(since, gameId).ToList();
        payloads.Should().NotBeEmpty();
        payloads.Should().OnlyContain(p => p.Factions.Count == 0);
    }

    [Fact]
    public async Task PersonShownToPlayers_HasNoGmPersonalNotes()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await gm.PostAsJsonAsync($"/api/games/{gameId}/people/{rook}/notes", new { content = "gm secret", visibility = "Personal" }))
            .EnsureSuccessStatusCode();

        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();

        PersonPayloadsToPlayers(since, gameId).Should().OnlyContain(p => p.Notes.Count == 0);
    }

    [Fact]
    public async Task PlayerNoteOnHiddenFaction_ViaPeopleRoute_404()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var hive = await CreateAsync(gm, gameId, "The Hive", hidden: true);
        (await player.PostAsJsonAsync($"/api/games/{gameId}/people/{hive.Id}/notes", new { content = "x", visibility = "Public" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GmNoteOnFaction_ViaPeopleRoute_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await gm.PostAsJsonAsync($"/api/games/{gameId}/people/{f.Id}/notes", new { content = "x", visibility = "Public" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetRelationship_Returns204()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await gm.PutAsJsonAsync(Url(gameId, $"/{a.Id}/relationships/{b.Id}"), new { value = 1 }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteFaction_ViaPeopleRoute_404_AndFactionRemains()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{f.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await gm.DeleteAsync($"/api/games/{gameId}/places/{f.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await gm.GetAsync(Url(gameId, $"/{f.Id}"))).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
