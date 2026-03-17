// backend/HeistLog.Tests/Invites/InvitesControllerTests.cs
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Invites;

public class InvitesControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public InvitesControllerTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient gmClient, Guid gameId)> CreateGameAsGmAsync(string email)
    {
        var gmClient = await _factory.CreateAuthenticatedClientAsync(email);
        var response = await gmClient.PostAsJsonAsync("/api/games",
            new { name = $"InviteTestGame_{Guid.NewGuid()}", description = (string?)null });
        response.EnsureSuccessStatusCode();
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        return (gmClient, game!.Id);
    }

    [Fact]
    public async Task GenerateInvite_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/games/{Guid.NewGuid()}/invites", new { expiryHours = (int?)null });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GenerateInvite_WhenNotGm_Returns403()
    {
        var (_, gameId) = await CreateGameAsGmAsync("invitegm1@example.com");
        var nonGmClient = await _factory.CreateAuthenticatedClientAsync("invitenotgm1@example.com");

        var response = await nonGmClient.PostAsJsonAsync(
            $"/api/games/{gameId}/invites", new { expiryHours = (int?)null });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GenerateInvite_WhenGm_Returns200WithToken()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("invitegm2@example.com");

        var response = await gmClient.PostAsJsonAsync(
            $"/api/games/{gameId}/invites", new { expiryHours = (int?)null });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var invite = await response.Content.ReadFromJsonAsync<PlayerInviteDto>();
        invite.Should().NotBeNull();
        invite!.GameId.Should().Be(gameId);
        invite.Token.Should().NotBeEmpty();
        invite.IsUsed.Should().BeFalse();
        invite.ExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task ConsumeInvite_WithValidToken_Returns200WithGame()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("invitegm3@example.com");

        // GM generates invite
        var inviteResp = await gmClient.PostAsJsonAsync(
            $"/api/games/{gameId}/invites", new { expiryHours = (int?)null });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        // Different user consumes invite
        var playerClient = await _factory.CreateAuthenticatedClientAsync("inviteplayer1@example.com");
        var response = await playerClient.PostAsJsonAsync(
            "/api/invites/consume", new { token = invite!.Token });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        game.Should().NotBeNull();
        game!.Id.Should().Be(gameId);
        game.Role.Should().Be("Player");
    }

    [Fact]
    public async Task ConsumeInvite_WithUnknownToken_Returns404()
    {
        var playerClient = await _factory.CreateAuthenticatedClientAsync("inviteunknown@example.com");

        var response = await playerClient.PostAsJsonAsync(
            "/api/invites/consume", new { token = Guid.NewGuid() });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ConsumeInvite_WithAlreadyUsedToken_Returns400()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("invitegm4@example.com");

        var inviteResp = await gmClient.PostAsJsonAsync(
            $"/api/games/{gameId}/invites", new { expiryHours = (int?)null });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        // First consumer uses it
        var player1 = await _factory.CreateAuthenticatedClientAsync("inviteplayer2@example.com");
        await player1.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        // Second consumer tries same token
        var player2 = await _factory.CreateAuthenticatedClientAsync("inviteplayer3@example.com");
        var response = await player2.PostAsJsonAsync(
            "/api/invites/consume", new { token = invite.Token });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
