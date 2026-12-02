using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Links;

public class EntityLinkTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    internal static string LinksUrl(Guid gameId, string rest = "") => $"/api/games/{gameId}/links{rest}";

    private static async Task<List<PersonDto>> PeopleAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<List<PersonDto>>($"/api/games/{gameId}/people"))!;

    private static object Body(Guid from, Guid to, string label, string color, bool mutual, bool hidden) =>
        new { fromId = from, toId = to, label, color, isMutual = mutual, isHiddenFromPlayers = hidden };

    internal static Task<HttpResponseMessage> CreateLink(HttpClient c, Guid gameId, Guid from, Guid to,
        string label = "owes money to", string color = "red", bool mutual = false, bool hidden = false) =>
        c.PostAsJsonAsync(LinksUrl(gameId), Body(from, to, label, color, mutual, hidden));

    internal static async Task<Guid> CreateLinkIdAsync(HttpClient c, Guid gameId, Guid from, Guid to,
        string label = "owes money to", string color = "red", bool mutual = false, bool hidden = false)
    {
        var resp = await CreateLink(c, gameId, from, to, label, color, mutual, hidden);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<EntityLinkCreated>())!.Id;
    }

    private static Task<HttpResponseMessage> UpdateLink(HttpClient c, Guid gameId, Guid linkId, Guid from, Guid to,
        string label = "owes money to", string color = "red", bool mutual = false, bool hidden = false) =>
        c.PutAsJsonAsync(LinksUrl(gameId, $"/{linkId}"), Body(from, to, label, color, mutual, hidden));

    private static async Task<FactionGraphDto> GraphAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<FactionGraphDto>(Url(gameId, "/graph")))!;

    [Fact]
    public async Task CreateLink_ShowsOnBothPages()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await CreateLink(gm, gameId, a.Id, b.Id)).StatusCode.Should().Be(HttpStatusCode.OK);

        var aLink = (await GetAsync(gm, gameId, a.Id)).Links.Should().ContainSingle().Subject;
        aLink.Direction.Should().Be("out");
        aLink.OtherId.Should().Be(b.Id);
        aLink.OtherName.Should().Be("B");
        aLink.Label.Should().Be("owes money to");
        aLink.Color.Should().Be("red");

        var bLink = (await GetAsync(gm, gameId, b.Id)).Links.Should().ContainSingle().Subject;
        bLink.Direction.Should().Be("in");
        bLink.OtherId.Should().Be(a.Id);
    }

    [Fact]
    public async Task CreateLink_SeveralBetweenSamePair_AllKept()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "one");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "two");
        await CreateLinkIdAsync(gm, gameId, b.Id, a.Id, "three");

        (await GetAsync(gm, gameId, a.Id)).Links.Select(l => l.Label).Should().Equal("one", "two", "three");
    }

    [Fact]
    public async Task CreateLink_LabelTrimmed_ColorLowercased()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "  feud  ", "RED");
        var l = (await GetAsync(gm, gameId, a.Id)).Links.Single();
        l.Label.Should().Be("feud");
        l.Color.Should().Be("red");
    }

    [Fact]
    public async Task CreateLink_BlankLabel_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await CreateLink(gm, gameId, a.Id, b.Id, "   ")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateLink_101Chars_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await CreateLink(gm, gameId, a.Id, b.Id, new string('x', 101))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CreateLink(gm, gameId, a.Id, b.Id, new string('x', 100))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateLink_BadColor_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await CreateLink(gm, gameId, a.Id, b.Id, color: "pink")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateLink_Self_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        (await CreateLink(gm, gameId, a.Id, a.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateLink_OtherGameFaction_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, game2) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var foreign = await CreateAsync(gm2, game2, "Foreign");
        (await CreateLink(gm, gameId, a.Id, foreign.Id)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetAsync(gm, gameId, a.Id)).Links.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLink_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await CreateLink(player, gameId, a.Id, b.Id)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateLink_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        (await UpdateLink(player, gameId, id, a.Id, b.Id, "x")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteLink_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        (await player.DeleteAsync(LinksUrl(gameId, $"/{id}"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateLink_ChangesEverything()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        (await UpdateLink(gm, gameId, id, b.Id, a.Id, "blood feud", "purple", mutual: true, hidden: true))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var l = (await GetAsync(gm, gameId, a.Id)).Links.Single();
        l.Id.Should().Be(id);
        l.Direction.Should().Be("in");
        l.Label.Should().Be("blood feud");
        l.Color.Should().Be("purple");
        l.IsMutual.Should().BeTrue();
        l.IsHiddenFromPlayers.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateLink_OtherGame_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, game2) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm2, game2, "A");
        var b = await CreateAsync(gm2, game2, "B");
        var id = await CreateLinkIdAsync(gm2, game2, a.Id, b.Id);
        var c = await CreateAsync(gm, gameId, "C");
        var d = await CreateAsync(gm, gameId, "D");
        (await UpdateLink(gm, gameId, id, c.Id, d.Id, "x")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await gm.DeleteAsync(LinksUrl(gameId, $"/{id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await GetAsync(gm2, game2, a.Id)).Links.Single().Label.Should().Be("owes money to");
    }

    [Fact]
    public async Task DeleteLink_Removes_204()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        (await gm.DeleteAsync(LinksUrl(gameId, $"/{id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetAsync(gm, gameId, a.Id)).Links.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteLink_UnknownId_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await gm.DeleteAsync(LinksUrl(gameId, $"/{Guid.NewGuid()}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task HiddenLink_InvisibleToPlayer_OnPageAndGraph()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "public");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "secret", hidden: true);

        (await GetAsync(player, gameId, a.Id)).Links.Should().ContainSingle().Which.Label.Should().Be("public");
        (await GetAsync(player, gameId, b.Id)).Links.Should().ContainSingle().Which.Label.Should().Be("public");
        (await GraphAsync(player, gameId)).Edges.Where(e => e.Kind == "link")
            .Should().ContainSingle().Which.Label.Should().Be("public");

        var gmLinks = (await GraphAsync(gm, gameId)).Edges.Where(e => e.Kind == "link").ToList();
        gmLinks.Should().HaveCount(2);
        gmLinks.Single(e => e.Label == "secret").IsHidden.Should().BeTrue();
        gmLinks.Single(e => e.Label == "public").IsHidden.Should().BeFalse();
    }

    [Fact]
    public async Task Link_ToHiddenFaction_InvisibleToPlayer()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        (await gm.PatchAsJsonAsync(Url(gameId, $"/{b.Id}/visibility"), new { isHiddenFromPlayers = true }))
            .EnsureSuccessStatusCode();

        (await GetAsync(player, gameId, a.Id)).Links.Should().BeEmpty();
        (await GraphAsync(player, gameId)).Edges.Should().NotContain(e => e.Kind == "link");
        (await GetAsync(gm, gameId, a.Id)).Links.Single().OtherIsHidden.Should().BeTrue();
    }

    [Fact]
    public async Task CreateHiddenLink_NotifiesGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var since = factory.Hub.Sends.Count;
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, hidden: true);
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }

    [Fact]
    public async Task CreateVisibleLink_NotifiesPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var since = factory.Hub.Sends.Count;
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task UpdateLink_HiddenToVisible_NotifiesPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, hidden: true);
        var since = factory.Hub.Sends.Count;
        (await UpdateLink(gm, gameId, id, a.Id, b.Id, hidden: false)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task UpdateLink_VisibleToHidden_NotifiesPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        var since = factory.Hub.Sends.Count;
        (await UpdateLink(gm, gameId, id, a.Id, b.Id, hidden: true)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task UpdateHiddenLink_StaysHidden_NotifiesGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var id = await CreateLinkIdAsync(gm, gameId, a.Id, b.Id, hidden: true);
        var since = factory.Hub.Sends.Count;
        (await UpdateLink(gm, gameId, id, a.Id, b.Id, "new text", hidden: true)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFaction_RemovesItsLinks()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await CreateLinkIdAsync(gm, gameId, a.Id, b.Id);
        await CreateLinkIdAsync(gm, gameId, b.Id, a.Id);
        (await gm.DeleteAsync(Url(gameId, $"/{a.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetAsync(gm, gameId, b.Id)).Links.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateLink_PersonToPerson_ShowsOnBothCards()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var lyssa = await CreatePersonAsync(gm, gameId, "Lyssa");
        await CreateLinkIdAsync(gm, gameId, rook, lyssa, "owes a debt to");

        var people = await PeopleAsync(gm, gameId);
        var r = people.Single(p => p.Id == rook).Links.Should().ContainSingle().Subject;
        r.Direction.Should().Be("out");
        r.OtherKind.Should().Be("person");
        r.OtherId.Should().Be(lyssa);
        r.OtherName.Should().Be("Lyssa");
        var l = people.Single(p => p.Id == lyssa).Links.Should().ContainSingle().Subject;
        l.Direction.Should().Be("in");
        l.OtherId.Should().Be(rook);
    }

    [Fact]
    public async Task CreateLink_PersonToFaction_ShowsOnCardAndPage()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var blue = await CreateAsync(gm, gameId, "Bluecoats");
        await CreateLinkIdAsync(gm, gameId, rook, blue.Id, "bribes");

        var card = (await PeopleAsync(gm, gameId)).Single(p => p.Id == rook).Links.Single();
        card.OtherKind.Should().Be("faction");
        card.OtherName.Should().Be("Bluecoats");
        var page = (await GetAsync(gm, gameId, blue.Id)).Links.Single();
        page.Direction.Should().Be("in");
        page.OtherKind.Should().Be("person");
        page.OtherName.Should().Be("Rook");
    }

    [Fact]
    public async Task CreateLink_PlaceEnd_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var place = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Docks", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>())!;
        (await CreateLink(gm, gameId, rook, place.Id)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CreateLink(gm, gameId, place.Id, rook)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateLink_OtherGamePerson_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, game2) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var foreign = await CreatePersonAsync(gm2, game2, "Foreign");
        (await CreateLink(gm, gameId, rook, foreign)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Link_ToHiddenPerson_InvisibleToPlayer()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var blue = await CreateAsync(gm, gameId, "Bluecoats");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await CreateLinkIdAsync(gm, gameId, blue.Id, rook);
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}/visibility", new { isHiddenFromPlayers = true }))
            .EnsureSuccessStatusCode();

        (await GetAsync(player, gameId, blue.Id)).Links.Should().BeEmpty();
        (await GraphAsync(player, gameId)).Edges.Should().NotContain(e => e.Kind == "link");
        (await GetAsync(gm, gameId, blue.Id)).Links.Single().OtherIsHidden.Should().BeTrue();
    }

    [Fact]
    public async Task PersonPlayerView_OmitsHiddenLinks()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var lyssa = await CreatePersonAsync(gm, gameId, "Lyssa");
        await CreateLinkIdAsync(gm, gameId, rook, lyssa, "secret", hidden: true);
        await CreateLinkIdAsync(gm, gameId, rook, lyssa, "public");

        (await PeopleAsync(player, gameId)).Single(p => p.Id == rook).Links.Should().ContainSingle()
            .Which.Label.Should().Be("public");

        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();
        var payloads = factory.Hub.Sends.Skip(since)
            .Where(s => s.Target == $"group:game:{gameId}:players" && s.Method == "PersonUpdated")
            .Select(s => (PersonDto)s.Args[0]!).ToList();
        payloads.Should().NotBeEmpty();
        payloads.Should().OnlyContain(p => p.Links.Count == 1 && p.Links[0].Label == "public");
    }

    [Fact]
    public async Task DeletePerson_RemovesTheirLinks()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var blue = await CreateAsync(gm, gameId, "Bluecoats");
        await CreateLinkIdAsync(gm, gameId, rook, blue.Id);
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}")).EnsureSuccessStatusCode();
        (await GetAsync(gm, gameId, blue.Id)).Links.Should().BeEmpty();
    }

    [Fact]
    public async Task LinkHiddenPerson_NotifiesGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook", hidden: true);
        var lyssa = await CreatePersonAsync(gm, gameId, "Lyssa");
        var since = factory.Hub.Sends.Count;
        await CreateLinkIdAsync(gm, gameId, rook, lyssa);
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }
}
