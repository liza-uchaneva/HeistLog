using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionCrewStatusTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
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
}
