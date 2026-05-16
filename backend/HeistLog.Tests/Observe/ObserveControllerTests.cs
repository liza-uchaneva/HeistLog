// backend/HeistLog.Tests/Observe/ObserveControllerTests.cs
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Observe;

public class ObserveControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task<(HttpClient gmClient, Guid gameId)> CreateGameAsGmAsync(string email)
    {
        var client = await factory.CreateAuthenticatedClientAsync(email);
        var resp = await client.PostAsJsonAsync("/api/games",
            new { name = $"ObserveTest_{Guid.NewGuid()}", description = (string?)null });
        resp.EnsureSuccessStatusCode();
        var game = await resp.Content.ReadFromJsonAsync<GameDto>();
        return (client, game!.Id);
    }

    private async Task<Guid> GenerateObserverTokenAsync(HttpClient gmClient, Guid gameId)
    {
        var resp = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);
        resp.EnsureSuccessStatusCode();
        var link = await resp.Content.ReadFromJsonAsync<ObserverLinkDto>();
        return link!.Token;
    }

    // ── missing / invalid token ───────────────────────────────────────────────

    [Fact]
    public async Task GetGameAsObserver_WithMissingToken_Returns403()
    {
        var (_, gameId) = await CreateGameAsGmAsync("obs-missing@test.com");
        var client = factory.CreateClient();

        var resp = await client.GetAsync($"/api/games/{gameId}/observe");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetGameAsObserver_WithInvalidToken_Returns403()
    {
        var (_, gameId) = await CreateGameAsGmAsync("obs-invalid@test.com");
        var client = factory.CreateClient();

        var resp = await client.GetAsync($"/api/games/{gameId}/observe?token={Guid.NewGuid()}");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetGameAsObserver_WithRevokedToken_Returns403()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obs-revoked@test.com");
        var token = await GenerateObserverTokenAsync(gmClient, gameId);

        // Revoke the link
        await gmClient.DeleteAsync($"/api/games/{gameId}/observer-link");

        var client = factory.CreateClient();
        var resp = await client.GetAsync($"/api/games/{gameId}/observe?token={token}");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetGameAsObserver_WithValidToken_GameNotFound_Returns403()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obs-notfound@test.com");
        var token = await GenerateObserverTokenAsync(gmClient, gameId);
        var client = factory.CreateClient();

        // Use a random game ID that doesn't exist — token not valid for this gameId
        var resp = await client.GetAsync($"/api/games/{Guid.NewGuid()}/observe?token={token}");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── happy path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetGameAsObserver_WithValidToken_Returns200WithObserverRole()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obs-happy@test.com");
        var token = await GenerateObserverTokenAsync(gmClient, gameId);
        var client = factory.CreateClient();

        var resp = await client.GetAsync($"/api/games/{gameId}/observe?token={token}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<GameDetailDto>();
        dto.Should().NotBeNull();
        dto!.MyRole.Should().Be("Observer");
        dto.Id.Should().Be(gameId);
    }

    [Fact]
    public async Task GetGameAsObserver_WithValidToken_OnlyShowsVisibleClocks()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obs-visibility@test.com");
        var token = await GenerateObserverTokenAsync(gmClient, gameId);

        // Create one visible and one hidden clock
        await gmClient.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Visible", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        await gmClient.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Hidden", segmentCount = 6, currentValue = 0, isVisibleToPlayers = false });

        var client = factory.CreateClient();
        var resp = await client.GetAsync($"/api/games/{gameId}/observe?token={token}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<GameDetailDto>();
        dto!.Clocks.Should().HaveCount(1);
        dto.Clocks[0].Name.Should().Be("Visible");
    }

    [Fact]
    public async Task GetGameAsObserver_WithValidToken_IncludesParticipants()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obs-participants@test.com");
        var token = await GenerateObserverTokenAsync(gmClient, gameId);
        var client = factory.CreateClient();

        var resp = await client.GetAsync($"/api/games/{gameId}/observe?token={token}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<GameDetailDto>();
        dto!.Participants.Should().HaveCount(1);
        dto.Participants[0].Role.Should().Be("GM");
    }
}
