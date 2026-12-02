using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionMembershipVisibilityTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static Task<HttpResponseMessage> SetHidden(HttpClient c, Guid gameId, Guid factionId, Guid personId, bool hidden) =>
        c.PutAsJsonAsync(Url(gameId, $"/{factionId}/members/{personId}/visibility"), new { isHiddenFromPlayers = hidden });

    private static async Task AddMember(HttpClient gm, Guid gameId, Guid factionId, Guid personId) =>
        (await gm.PostAsync(Url(gameId, $"/{factionId}/members/{personId}"), null)).EnsureSuccessStatusCode();

    private static async Task<List<PersonDto>> PeopleAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<List<PersonDto>>($"/api/games/{gameId}/people"))!;

    private static async Task<FactionSummaryDto> SummaryAsync(HttpClient c, Guid gameId, Guid id) =>
        (await c.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId)))!.Single(f => f.Id == id);

    [Fact]
    public async Task SetMemberHidden_Persists()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await AddMember(gm, gameId, f.Id, rook);
        (await SetHidden(gm, gameId, f.Id, rook, true)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync(gm, gameId, f.Id)).Members.Single().IsMembershipHidden.Should().BeTrue();
    }

    [Fact]
    public async Task HiddenMembership_InvisibleToPlayerEverywhere()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var lyssa = await CreatePersonAsync(gm, gameId, "Lyssa");
        await AddMember(gm, gameId, f.Id, rook);
        await AddMember(gm, gameId, f.Id, lyssa);
        (await SetHidden(gm, gameId, f.Id, rook, true)).EnsureSuccessStatusCode();

        (await GetAsync(player, gameId, f.Id)).Members.Select(m => m.PersonId).Should().Equal(lyssa);
        (await SummaryAsync(player, gameId, f.Id)).MemberCount.Should().Be(1);
        var people = await PeopleAsync(player, gameId);
        people.Single(p => p.Id == rook).Factions.Should().BeEmpty();
        people.Single(p => p.Id == lyssa).Factions.Should().ContainSingle(b => b.Id == f.Id);

        (await SummaryAsync(gm, gameId, f.Id)).MemberCount.Should().Be(2);
        (await PeopleAsync(gm, gameId)).Single(p => p.Id == rook).Factions.Should().ContainSingle(b => b.Id == f.Id);
    }

    [Fact]
    public async Task HiddenMembership_PersonPlayerView_NoBadge()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await AddMember(gm, gameId, f.Id, rook);
        (await SetHidden(gm, gameId, f.Id, rook, true)).EnsureSuccessStatusCode();

        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();
        var payloads = factory.Hub.Sends.Skip(since)
            .Where(s => s.Target == $"group:game:{gameId}:players" && s.Method == "PersonUpdated")
            .Select(s => (PersonDto)s.Args[0]!).ToList();
        payloads.Should().NotBeEmpty();
        payloads.Should().OnlyContain(p => p.Factions.Count == 0);
    }

    [Fact]
    public async Task SetMemberHidden_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await AddMember(gm, gameId, f.Id, rook);
        (await SetHidden(player, gameId, f.Id, rook, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SetMemberHidden_NotAMember_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await SetHidden(gm, gameId, f.Id, rook, true)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetMemberHidden_NotifiesPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Lampblacks");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await AddMember(gm, gameId, f.Id, rook);
        var since = factory.Hub.Sends.Count;
        (await SetHidden(gm, gameId, f.Id, rook, true)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }
}
