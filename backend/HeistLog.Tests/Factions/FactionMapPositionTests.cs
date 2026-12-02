using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionMapPositionTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static async Task<FactionGraphDto> GraphAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<FactionGraphDto>(Url(gameId, "/graph")))!;

    private static Task<HttpResponseMessage> SetPos(HttpClient c, Guid gameId, string nodeId, double x, double y) =>
        c.PutAsJsonAsync(Url(gameId, "/map-position"), new { nodeId, x, y });

    [Fact]
    public async Task Graph_NewNodes_HaveNullPosition()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        await CreateAsync(gm, gameId, "A");
        var g = await GraphAsync(gm, gameId);
        g.Nodes.Should().OnlyContain(n => n.X == null && n.Y == null);
    }

    [Fact]
    public async Task SetPosition_Faction_ShowsInGraph()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        (await SetPos(gm, gameId, a.Id.ToString(), 120.5, -40)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var node = (await GraphAsync(gm, gameId)).Nodes.Single(n => n.Id == a.Id.ToString());
        node.X.Should().Be(120.5);
        node.Y.Should().Be(-40);
    }

    [Fact]
    public async Task SetPosition_Crew_ShowsInGraph()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        (await SetPos(gm, gameId, "crew", 10, 20)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var crew = (await GraphAsync(player, gameId)).Nodes.Single(n => n.Kind == "crew");
        crew.X.Should().Be(10);
        crew.Y.Should().Be(20);
    }

    [Fact]
    public async Task SetPosition_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        (await SetPos(player, gameId, a.Id.ToString(), 1, 1)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await GraphAsync(gm, gameId)).Nodes.Single(n => n.Id == a.Id.ToString()).X.Should().BeNull();
    }

    [Fact]
    public async Task SetPosition_PlaceId_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var place = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Docks", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>())!;
        (await SetPos(gm, gameId, place.Id.ToString(), 1, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetPosition_OtherGameFaction_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, other) = await SetupGameAsync(factory);
        var foreign = await CreateAsync(gm2, other, "Foreign");
        (await SetPos(gm, gameId, foreign.Id.ToString(), 1, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetPosition_NotAGuid_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetPos(gm, gameId, "banana", 1, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetPosition_NonFinite_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var body = new StringContent("{\"nodeId\":\"crew\",\"x\":1e309,\"y\":0}", Encoding.UTF8, "application/json");
        (await gm.PutAsync(Url(gameId, "/map-position"), body)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SetPosition_HiddenFaction_GmOnlyBroadcast_AndPlayerGraphOmitsIt()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var h = await CreateAsync(gm, gameId, "Hidden", hidden: true);
        var since = factory.Hub.Sends.Count;
        (await SetPos(gm, gameId, h.Id.ToString(), 5, 5)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
        (await GraphAsync(player, gameId)).Nodes.Should().NotContain(n => n.Id == h.Id.ToString());
    }

    [Fact]
    public async Task SetPosition_VisibleFaction_BroadcastToPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var since = factory.Hub.Sends.Count;
        (await SetPos(gm, gameId, a.Id.ToString(), 5, 5)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }
}
