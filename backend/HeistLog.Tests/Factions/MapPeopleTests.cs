using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using HeistLog.Tests.Links;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class MapPeopleTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static async Task<FactionGraphDto> GraphAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<FactionGraphDto>(Url(gameId, "/graph")))!;

    private static Task<HttpResponseMessage> SetOnMap(HttpClient c, Guid gameId, Guid personId, bool onMap) =>
        c.PutAsJsonAsync(Url(gameId, $"/map-people/{personId}"), new { onMap });

    private static FactionGraphNodeDto? Node(FactionGraphDto g, Guid id) =>
        g.Nodes.SingleOrDefault(n => n.Id == id.ToString());

    [Fact]
    public async Task Graph_PersonWithoutLinks_Absent()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        Node(await GraphAsync(gm, gameId), rook).Should().BeNull();
    }

    [Fact]
    public async Task Graph_PersonWithLink_PresentAsPersonNode()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var blue = await CreateAsync(gm, gameId, "Bluecoats");
        var linkId = await EntityLinkTests.CreateLinkIdAsync(gm, gameId, rook, blue.Id, "bribes");

        var g = await GraphAsync(gm, gameId);
        var n = Node(g, rook)!;
        n.Kind.Should().Be("person");
        n.Name.Should().Be("Rook");
        n.IsOnMap.Should().BeFalse();
        g.Edges.Should().ContainSingle(e => e.Id == linkId.ToString() && e.From == rook.ToString() && e.To == blue.Id.ToString());
        Node(g, blue.Id)!.Kind.Should().Be("faction");
    }

    [Fact]
    public async Task Graph_PersonOnMapFlag_PresentWithoutLinks()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await SetOnMap(gm, gameId, rook, true)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        Node(await GraphAsync(gm, gameId), rook)!.IsOnMap.Should().BeTrue();
        Node(await GraphAsync(player, gameId), rook).Should().NotBeNull();

        (await SetOnMap(gm, gameId, rook, false)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        Node(await GraphAsync(gm, gameId), rook).Should().BeNull();
    }

    [Fact]
    public async Task Graph_RemoveFromMap_PersonWithLinks_Stays()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var lyssa = await CreatePersonAsync(gm, gameId, "Lyssa");
        await EntityLinkTests.CreateLinkIdAsync(gm, gameId, rook, lyssa);
        (await SetOnMap(gm, gameId, rook, true)).EnsureSuccessStatusCode();
        (await SetOnMap(gm, gameId, rook, false)).EnsureSuccessStatusCode();
        var n = Node(await GraphAsync(gm, gameId), rook)!;
        n.IsOnMap.Should().BeFalse();
    }

    [Fact]
    public async Task Graph_Player_PersonWithOnlyHiddenLink_Absent()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var blue = await CreateAsync(gm, gameId, "Bluecoats");
        await EntityLinkTests.CreateLinkIdAsync(gm, gameId, rook, blue.Id, hidden: true);
        Node(await GraphAsync(gm, gameId), rook).Should().NotBeNull();
        var pg = await GraphAsync(player, gameId);
        Node(pg, rook).Should().BeNull();
        pg.Edges.Should().NotContain(e => e.Kind == "link");
    }

    [Fact]
    public async Task Graph_Player_HiddenPerson_AbsentEvenIfOnMap()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook", hidden: true);
        (await SetOnMap(gm, gameId, rook, true)).EnsureSuccessStatusCode();
        Node(await GraphAsync(gm, gameId), rook)!.IsHidden.Should().BeTrue();
        Node(await GraphAsync(player, gameId), rook).Should().BeNull();
    }

    [Fact]
    public async Task Graph_PersonBadges_HideHiddenMembershipForPlayer()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await gm.PostAsync(Url(gameId, $"/{b.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();
        (await gm.PostAsync(Url(gameId, $"/{a.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();
        (await gm.PutAsJsonAsync(Url(gameId, $"/{b.Id}/members/{rook}/visibility"), new { isHiddenFromPlayers = true }))
            .EnsureSuccessStatusCode();
        (await SetOnMap(gm, gameId, rook, true)).EnsureSuccessStatusCode();

        Node(await GraphAsync(gm, gameId), rook)!.Badges.Select(x => x.Name).Should().Equal("A", "B");
        Node(await GraphAsync(player, gameId), rook)!.Badges.Select(x => x.Name).Should().Equal("A");
    }

    [Fact]
    public async Task SetPersonOnMap_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await SetOnMap(player, gameId, rook, true)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SetPersonOnMap_PlaceId_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var place = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Docks", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>())!;
        (await SetOnMap(gm, gameId, place.Id, true)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetPersonOnMap_HiddenPerson_NotifiesGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook", hidden: true);
        var since = factory.Hub.Sends.Count;
        (await SetOnMap(gm, gameId, rook, true)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }

    [Fact]
    public async Task SetMapPosition_Person_Persists()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await SetOnMap(gm, gameId, rook, true)).EnsureSuccessStatusCode();
        (await gm.PutAsJsonAsync(Url(gameId, "/map-position"), new { nodeId = rook.ToString(), x = 10.5, y = -3 }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var n = Node(await GraphAsync(gm, gameId), rook)!;
        n.X.Should().Be(10.5);
        n.Y.Should().Be(-3);
    }
}
