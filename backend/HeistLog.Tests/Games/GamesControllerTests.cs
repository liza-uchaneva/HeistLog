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

        // Create a game and capture its Id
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
        // A random game ID this user has no row for
        var response = await client.GetAsync($"/api/games/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetGame_WhenGm_ReturnsDetailWithParticipants()
    {
        var client = await _factory.CreateAuthenticatedClientAsync("gamedetail-gm@example.com");

        // Create a game first
        var createResp = await client.PostAsJsonAsync("/api/games",
            new { name = "Detail Test Game", description = "desc" });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResp.Content.ReadFromJsonAsync<GameDto>();
        created.Should().NotBeNull();

        // Fetch game detail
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
}
