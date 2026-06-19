// backend/HeistLog.Tests/Games/GamesControllerTests.cs
using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Games;

public class GamesControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public GamesControllerTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task<(HttpClient gmClient, Guid gameId)> CreateGameAsGmAsync(string email)
    {
        var gmClient = await _factory.CreateAuthenticatedClientAsync(email);
        var response = await gmClient.PostAsJsonAsync("/api/games",
            new { name = $"TestGame_{Guid.NewGuid()}", description = (string?)null });
        response.EnsureSuccessStatusCode();
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        return (gmClient, game!.Id);
    }

    private async Task<(HttpClient gmClient, HttpClient playerClient, Guid gameId, string playerId)>
        CreateGameWithPlayerAsync(string gmEmail, string playerEmail)
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync(gmEmail);

        var inviteResp = await gmClient.PostAsJsonAsync(
            $"/api/games/{gameId}/invites", new { expiryHours = (int?)null });
        inviteResp.EnsureSuccessStatusCode();
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        var playerClient = await _factory.CreateAuthenticatedClientAsync(playerEmail);
        var joinResp = await playerClient.PostAsJsonAsync(
            "/api/invites/consume", new { token = invite!.Token });
        joinResp.EnsureSuccessStatusCode();

        var detailResp = await gmClient.GetAsync($"/api/games/{gameId}");
        detailResp.EnsureSuccessStatusCode();
        var detail = await detailResp.Content.ReadFromJsonAsync<GameDetailDto>();
        var playerParticipant = detail!.Participants.First(p => p.Role == "Player");

        return (gmClient, playerClient, gameId, playerParticipant.UserId);
    }

    // ── existing tests ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetGames_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/games");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateGame_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/games", new { name = "Test", description = (string?)null });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateGame_WithValidData_Returns201WithGame()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("creator1@example.com");

        var response = await client.PostAsJsonAsync("/api/games",
            new { name = "Shadow Operatives", description = "A heist campaign" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        game.Should().NotBeNull();
        game!.Name.Should().Be("Shadow Operatives");
        game.Description.Should().Be("A heist campaign");
        game.Role.Should().Be("GM");
    }

    [Fact]
    public async Task GetGames_WhenUserHasNoGames_ReturnsEmptyList()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("nogames@example.com");

        var response = await client.GetAsync("/api/games");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var games = await response.Content.ReadFromJsonAsync<List<GameDto>>();
        games.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task GetGames_AfterCreatingGame_ReturnsGameWithGmRole()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("gmlist@example.com");

        var createResponse = await client.PostAsJsonAsync("/api/games",
            new { name = $"ListTest_{Guid.NewGuid()}", description = (string?)null });
        var created = await createResponse.Content.ReadFromJsonAsync<GameDto>();
        created.Should().NotBeNull();

        var response = await client.GetAsync("/api/games");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var games = await response.Content.ReadFromJsonAsync<List<GameDto>>();
        games.Should().NotBeNull();
        games!.Should().Contain(g => g.Id == created!.Id && g.Role == "GM");
    }

    [Fact]
    public async Task GetGame_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync($"/api/games/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetGame_WhenNotParticipant_Returns404()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("notinit-getgame@example.com");
        var response = await client.GetAsync($"/api/games/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetGame_WhenGm_ReturnsDetailWithParticipants()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("gamedetail-gm@example.com");

        var createResp = await client.PostAsJsonAsync("/api/games",
            new { name = "Detail Test Game", description = "desc" });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<GameDto>();
        created.Should().NotBeNull();

        var response = await client.GetAsync($"/api/games/{created!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await response.Content.ReadFromJsonAsync<GameDetailDto>();
        detail.Should().NotBeNull();
        detail!.Id.Should().Be(created.Id);
        detail.Name.Should().Be("Detail Test Game");
        detail.Description.Should().Be("desc");
        detail.MyRole.Should().Be("GM");
        detail.Participants.Should().HaveCount(1);
        detail.Participants[0].Role.Should().Be("GM");
        detail.Participants[0].DisplayName.Should().NotBeNullOrEmpty();
    }

    // ── UpdateGame ────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateGame_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.PatchAsJsonAsync($"/api/games/{Guid.NewGuid()}",
            new { name = "New Name", description = (string?)null });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateGame_WhenNotGm_Returns403()
    {
        var (_, playerClient, gameId, _) = await CreateGameWithPlayerAsync(
            "updategm1@example.com", "updateplayer1@example.com");

        var response = await playerClient.PatchAsJsonAsync($"/api/games/{gameId}",
            new { name = "Hacked Name", description = (string?)null });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateGame_WhenGm_Returns200WithUpdatedGame()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("updategm2@example.com");

        var response = await gmClient.PatchAsJsonAsync($"/api/games/{gameId}",
            new { name = "Renamed Game", description = "Updated desc" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var detail = await response.Content.ReadFromJsonAsync<GameDetailDto>();
        detail.Should().NotBeNull();
        detail!.Name.Should().Be("Renamed Game");
        detail.Description.Should().Be("Updated desc");
    }

    // ── DeleteGame ────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteGame_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.DeleteAsync($"/api/games/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteGame_WhenNotGm_Returns403()
    {
        var (_, playerClient, gameId, _) = await CreateGameWithPlayerAsync(
            "deletegm1@example.com", "deleteplayer1@example.com");

        var response = await playerClient.DeleteAsync($"/api/games/{gameId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteGame_WhenGm_Returns204AndGameIsGone()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("deletegm2@example.com");

        var deleteResp = await gmClient.DeleteAsync($"/api/games/{gameId}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getResp = await gmClient.GetAsync($"/api/games/{gameId}");
        getResp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ── LeaveGame ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task LeaveGame_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.DeleteAsync($"/api/games/{Guid.NewGuid()}/participants/me");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task LeaveGame_WhenGm_Returns400()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("leavegm1@example.com");

        var response = await gmClient.DeleteAsync($"/api/games/{gameId}/participants/me");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task LeaveGame_WhenPlayer_Returns204AndPlayerIsRemoved()
    {
        var (gmClient, playerClient, gameId, _) = await CreateGameWithPlayerAsync(
            "leavegm2@example.com", "leaveplayer2@example.com");

        var leaveResp = await playerClient.DeleteAsync($"/api/games/{gameId}/participants/me");
        leaveResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var detailResp = await gmClient.GetAsync($"/api/games/{gameId}");
        var detail = await detailResp.Content.ReadFromJsonAsync<GameDetailDto>();
        detail!.Participants.Should().HaveCount(1);
        detail.Participants[0].Role.Should().Be("GM");
    }

    // ── RemoveParticipant ─────────────────────────────────────────────────────

    [Fact]
    public async Task RemoveParticipant_WhenUnauthenticated_Returns401()
    {
        var client = _factory.CreateClient();
        var response = await client.DeleteAsync($"/api/games/{Guid.NewGuid()}/participants/someuser");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RemoveParticipant_WhenNotGm_Returns403()
    {
        var (_, playerClient, gameId, _) = await CreateGameWithPlayerAsync(
            "kickgm1@example.com", "kickplayer1@example.com");

        var response = await playerClient.DeleteAsync($"/api/games/{gameId}/participants/someUserId");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task RemoveParticipant_WhenTargetNotInGame_Returns404()
    {
        var (gmClient, gameId) = await CreateGameAsGmAsync("kickgm2@example.com");

        var response = await gmClient.DeleteAsync($"/api/games/{gameId}/participants/nonexistent-user-id");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RemoveParticipant_WhenGmKicksPlayer_Returns204AndPlayerIsGone()
    {
        var (gmClient, _, gameId, playerId) = await CreateGameWithPlayerAsync(
            "kickgm3@example.com", "kickplayer3@example.com");

        var kickResp = await gmClient.DeleteAsync($"/api/games/{gameId}/participants/{playerId}");
        kickResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var detailResp = await gmClient.GetAsync($"/api/games/{gameId}");
        var detail = await detailResp.Content.ReadFromJsonAsync<GameDetailDto>();
        detail!.Participants.Should().HaveCount(1);
        detail.Participants[0].Role.Should().Be("GM");
    }
}
