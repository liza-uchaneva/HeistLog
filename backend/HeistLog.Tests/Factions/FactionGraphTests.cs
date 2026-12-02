using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionGraphTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static async Task<FactionGraphDto> GraphAsync(HttpClient c, Guid gameId) =>
        (await c.GetFromJsonAsync<FactionGraphDto>(Url(gameId, "/graph")))!;

    [Fact]
    public async Task Graph_EmptyGame_OnlyCrewNode()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var g = await GraphAsync(gm, gameId);
        g.Nodes.Should().ContainSingle();
        g.Nodes[0].Should().BeEquivalentTo(new FactionGraphNodeDto("crew", "crew", "Crew", null, false, null, null, false, []));
        g.Edges.Should().BeEmpty();
    }

    [Fact]
    public async Task Graph_EdgesFromLinksAndCrewStatus()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        var linkId = await HeistLog.Tests.Links.EntityLinkTests.CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "owes money to", "red", mutual: true);
        (await gm.PutAsJsonAsync(Url(gameId, $"/{a.Id}/crew-status"), new { value = 2 })).EnsureSuccessStatusCode();

        var g = await GraphAsync(gm, gameId);
        g.Nodes.Select(n => n.Id).Should().Equal("crew", a.Id.ToString(), b.Id.ToString());
        g.Edges.Should().BeEquivalentTo(new[]
        {
            new FactionGraphEdgeDto(linkId.ToString(), "link", a.Id.ToString(), b.Id.ToString(), null, "owes money to", "red", true, false),
            new FactionGraphEdgeDto($"crew|{a.Id}", "crew", "crew", a.Id.ToString(), 2, null, null, false, false),
        });
    }

    [Fact]
    public async Task Graph_Player_HiddenFactionAndItsEdgesRemoved()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B", hidden: true);
        await HeistLog.Tests.Links.EntityLinkTests.CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "one");
        await HeistLog.Tests.Links.EntityLinkTests.CreateLinkIdAsync(gm, gameId, b.Id, a.Id, "two");
        (await gm.PutAsJsonAsync(Url(gameId, $"/{b.Id}/crew-status"), new { value = -3 })).EnsureSuccessStatusCode();

        var g = await GraphAsync(player, gameId);
        g.Nodes.Select(n => n.Id).Should().Equal("crew", a.Id.ToString());
        g.Edges.Should().BeEmpty();
        g.Nodes.Should().OnlyContain(n => !n.IsHidden);
    }

    [Fact]
    public async Task Graph_Gm_HiddenFactionMarked()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var b = await CreateAsync(gm, gameId, "B", hidden: true);
        var g = await GraphAsync(gm, gameId);
        g.Nodes.Single(n => n.Id == b.Id.ToString()).IsHidden.Should().BeTrue();
    }

    [Fact]
    public async Task Graph_NonParticipant_403()
    {
        var (_, _, gameId) = await SetupGameAsync(factory);
        var outsider = await factory.CreateAuthenticatedClientAsync($"fac-out-{Guid.NewGuid()}@test.com");
        (await outsider.GetAsync(Url(gameId, "/graph"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
