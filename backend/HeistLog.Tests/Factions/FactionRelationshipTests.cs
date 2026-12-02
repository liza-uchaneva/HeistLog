using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Infrastructure.Data;
using HeistLog.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionRelationshipTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private static Task<HttpResponseMessage> SetRel(HttpClient c, Guid gameId, Guid from, Guid to, int value) =>
        c.PutAsJsonAsync(Url(gameId, $"/{from}/relationships/{to}"), new { value });

    [Fact]
    public async Task CrewStatus_SetToMinus3_Persists()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await gm.PutAsJsonAsync(Url(gameId, $"/{f.Id}/crew-status"), new { value = -3 }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync(gm, gameId, f.Id)).CrewStatus.Should().Be(-3);
    }

    [Fact]
    public async Task CrewStatus_4_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await gm.PutAsJsonAsync(Url(gameId, $"/{f.Id}/crew-status"), new { value = 4 }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CrewStatus_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await player.PutAsJsonAsync(Url(gameId, $"/{f.Id}/crew-status"), new { value = 1 }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Relationship_Directional()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await SetRel(gm, gameId, a.Id, b.Id, 2)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await SetRel(gm, gameId, b.Id, a.Id, -1)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var dto = await GetAsync(gm, gameId, a.Id);
        dto.Outgoing.Single(r => r.FactionId == b.Id).Value.Should().Be(2);
        dto.Incoming.Single(r => r.FactionId == b.Id).Value.Should().Be(-1);
    }

    [Fact]
    public async Task Relationship_SetTwiceThenZero_UpsertsThenDeletes()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");

        (await SetRel(gm, gameId, a.Id, b.Id, 2)).EnsureSuccessStatusCode();
        (await SetRel(gm, gameId, a.Id, b.Id, 3)).EnsureSuccessStatusCode();
        (await GetAsync(gm, gameId, a.Id)).Outgoing.Single(r => r.FactionId == b.Id).Value.Should().Be(3);

        (await SetRel(gm, gameId, a.Id, b.Id, 0)).EnsureSuccessStatusCode();
        (await GetAsync(gm, gameId, a.Id)).Outgoing.Single(r => r.FactionId == b.Id).Value.Should().Be(0);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.FactionRelationships.AnyAsync(r => r.FromFactionId == a.Id && r.ToFactionId == b.Id))
            .Should().BeFalse();
    }

    [Fact]
    public async Task Relationship_ToSelf_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        (await SetRel(gm, gameId, a.Id, a.Id, 1)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Relationship_OutOfRange_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await SetRel(gm, gameId, a.Id, b.Id, -4)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Relationship_OtherGameFaction_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, otherGame) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var foreign = await CreateAsync(gm2, otherGame, "Foreign");
        (await SetRel(gm, gameId, a.Id, foreign.Id, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Relationship_PersonIdAsTarget_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var person = await CreatePersonAsync(gm, gameId, "Rook");
        (await SetRel(gm, gameId, a.Id, person, 1)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Relationship_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        (await SetRel(player, gameId, a.Id, b.Id, 1)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Relationship_ToHiddenFaction_PlayerDetailOmitsRow()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B", hidden: true);
        (await SetRel(gm, gameId, b.Id, a.Id, 3)).EnsureSuccessStatusCode();
        (await SetRel(gm, gameId, a.Id, b.Id, -2)).EnsureSuccessStatusCode();

        var forPlayer = await GetAsync(player, gameId, a.Id);
        forPlayer.Incoming.Should().NotContain(r => r.FactionId == b.Id);
        forPlayer.Outgoing.Should().NotContain(r => r.FactionId == b.Id);

        var forGm = await GetAsync(gm, gameId, a.Id);
        forGm.Incoming.Single(r => r.FactionId == b.Id).IsHiddenFromPlayers.Should().BeTrue();
    }

    [Fact]
    public async Task Relationship_InvolvingHidden_BroadcastGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B", hidden: true);
        var since = factory.Hub.Sends.Count;
        (await SetRel(gm, gameId, a.Id, b.Id, 1)).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }
}
