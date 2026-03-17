// backend/HeistLog.Tests/ObserverLinks/ObserverLinksControllerTests.cs
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.ObserverLinks;

public class ObserverLinksControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public ObserverLinksControllerTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient gmClient, Guid gameId)> CreateGameAsGmAsync(string email)
    {
        var gmClient = await _factory.CreateAuthenticatedClientAsync(email);
        var response = await gmClient.PostAsJsonAsync("/api/games",
            new { name = $"ObserverTestGame_{Guid.NewGuid()}", description = (string?)null });
        response.EnsureSuccessStatusCode();
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        return (gmClient, game!.Id);
    }

    [Fact]
    public async Task GenerateObserverLink_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync($"/api/games/{Guid.NewGuid()}/observer-link", null);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GenerateObserverLink_WhenNotGm_Returns403()
    {
        var (_, gameId) = await CreateGameAsGmAsync("obsgm1@example.com");
        var nonGmClient = await _factory.CreateAuthenticatedClientAsync("obsnotgm1@example.com");

        var response = await nonGmClient.PostAsync($"/api/games/{gameId}/observer-link", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GenerateObserverLink_WhenGm_Returns200WithToken()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obsgm2@example.com");

        var response = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var link = await response.Content.ReadFromJsonAsync<ObserverLinkDto>();
        link.Should().NotBeNull();
        link!.Id.Should().NotBeEmpty();
        link.GameId.Should().Be(gameId);
        link.Token.Should().NotBeEmpty();
        link.IsRevoked.Should().BeFalse();
        link.CreatedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task GenerateObserverLink_ReplacesExistingLink()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obsgm3@example.com");

        // Generate first link
        var firstResp = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);
        firstResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var firstLink = await firstResp.Content.ReadFromJsonAsync<ObserverLinkDto>();

        // Generate second link — should replace first
        var secondResp = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);
        secondResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var secondLink = await secondResp.Content.ReadFromJsonAsync<ObserverLinkDto>();

        secondLink!.Token.Should().NotBe(firstLink!.Token);

        // First token should now be invalid
        var validateFirst = await gmClient.GetAsync(
            $"/api/games/{gameId}/observer-link/validate?token={firstLink.Token}");
        validateFirst.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RevokeObserverLink_WhenGm_Returns204()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obsgm4@example.com");
        await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);

        var response = await gmClient.DeleteAsync($"/api/games/{gameId}/observer-link");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ValidateObserverLink_WithValidToken_Returns200()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obsgm5@example.com");
        var linkResp = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);
        var link = await linkResp.Content.ReadFromJsonAsync<ObserverLinkDto>();

        // Validate does not require authentication
        var anonClient = _factory.CreateClient();
        var response = await anonClient.GetAsync(
            $"/api/games/{gameId}/observer-link/validate?token={link!.Token}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ValidateObserverLink_WithRevokedToken_Returns403()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("obsgm6@example.com");
        var linkResp = await gmClient.PostAsync($"/api/games/{gameId}/observer-link", null);
        var link = await linkResp.Content.ReadFromJsonAsync<ObserverLinkDto>();

        // Revoke the link
        await gmClient.DeleteAsync($"/api/games/{gameId}/observer-link");

        var anonClient = _factory.CreateClient();
        var response = await anonClient.GetAsync(
            $"/api/games/{gameId}/observer-link/validate?token={link!.Token}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
