using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionMemberTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static Task<HttpResponseMessage> AddMember(HttpClient c, Guid gameId, Guid factionId, Guid personId) =>
        c.PostAsync(Url(gameId, $"/{factionId}/members/{personId}"), null);

    private static async Task<PersonDto> PersonAsync(HttpClient c, Guid gameId, Guid personId) =>
        (await c.GetFromJsonAsync<List<PersonDto>>($"/api/games/{gameId}/people"))!.Single(p => p.Id == personId);

    [Fact]
    public async Task AddMember_ThenDetailListsPerson_AndPersonDtoHasBadge()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");

        (await AddMember(gm, gameId, f.Id, rook)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GetAsync(gm, gameId, f.Id)).Members.Select(m => m.Name).Should().Equal("Rook");
        (await PersonAsync(gm, gameId, rook)).Factions.Select(b => b.Name).Should().Equal("Bluecoats");
    }

    [Fact]
    public async Task AddMember_Twice_NoDuplicate()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(gm, gameId, f.Id, rook)).EnsureSuccessStatusCode();
        (await AddMember(gm, gameId, f.Id, rook)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync(gm, gameId, f.Id)).Members.Should().HaveCount(1);
    }

    [Fact]
    public async Task AddMember_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(player, gameId, f.Id, rook)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PersonInTwoFactions_TwoBadges()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "Bluecoats");
        var b = await CreateAsync(gm, gameId, "Red Sashes");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(gm, gameId, a.Id, rook)).EnsureSuccessStatusCode();
        (await AddMember(gm, gameId, b.Id, rook)).EnsureSuccessStatusCode();
        (await PersonAsync(gm, gameId, rook)).Factions.Select(x => x.Name)
            .Should().BeEquivalentTo("Bluecoats", "Red Sashes");
    }

    [Fact]
    public async Task AddMember_PersonFromOtherGame_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, otherGame) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var foreigner = await CreatePersonAsync(gm2, otherGame, "Stranger");
        (await AddMember(gm, gameId, f.Id, foreigner)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AddMember_PlaceId_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var place = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Docks", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>())!;
        (await AddMember(gm, gameId, f.Id, place.Id)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task HiddenFaction_PlayerPersonDto_NoBadge_GmHasBadge()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(gm, gameId, f.Id, rook)).EnsureSuccessStatusCode();

        (await PersonAsync(player, gameId, rook)).Factions.Should().BeEmpty();
        (await PersonAsync(gm, gameId, rook)).Factions.Should().ContainSingle();
    }

    [Fact]
    public async Task HiddenPerson_PlayerFactionMembersAndCount_Exclude()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var spy = await CreatePersonAsync(gm, gameId, "Spy", hidden: true);
        (await AddMember(gm, gameId, f.Id, rook)).EnsureSuccessStatusCode();
        (await AddMember(gm, gameId, f.Id, spy)).EnsureSuccessStatusCode();

        (await GetAsync(player, gameId, f.Id)).Members.Select(m => m.Name).Should().Equal("Rook");
        (await player.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId)))!.Single().MemberCount.Should().Be(1);
        (await GetAsync(gm, gameId, f.Id)).Members.Should().HaveCount(2);
        (await gm.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId)))!.Single().MemberCount.Should().Be(2);
    }

    [Fact]
    public async Task RemoveMember_ThenGone()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(gm, gameId, f.Id, rook)).EnsureSuccessStatusCode();
        (await gm.DeleteAsync(Url(gameId, $"/{f.Id}/members/{rook}"))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync(gm, gameId, f.Id)).Members.Should().BeEmpty();
    }

    [Fact]
    public async Task RemoveMember_NotMember_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await gm.DeleteAsync(Url(gameId, $"/{f.Id}/members/{rook}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeletePerson_RemovesMembership()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await AddMember(gm, gameId, f.Id, rook)).EnsureSuccessStatusCode();
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}")).EnsureSuccessStatusCode();
        (await GetAsync(gm, gameId, f.Id)).Members.Should().BeEmpty();
    }

    [Fact]
    public async Task TogglePersonHidden_SendsFactionsChanged()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}/visibility", new { isHiddenFromPlayers = true }))
            .EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }
}
