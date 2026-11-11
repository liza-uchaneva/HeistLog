using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class CharacterDeleteTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private const string CharacterTemplate = """
        meta: { game: HeistLog, sheet_type: character, version: "1.0" }
        sections:
          - id: header
            fields:
              - { id: name, label: NAME, type: text }
        """;

    private async Task<(HttpClient gm, HttpClient p1, HttpClient p2, Guid gameId)> SetupTwoPlayersAsync()
    {
        var gm = await factory.CreateAuthenticatedClientAsync($"cd-gm-{Guid.NewGuid()}@test.com");
        var game = await (await gm.PostAsJsonAsync("/api/games", new { name = $"G_{Guid.NewGuid()}", description = (string?)null }))
            .Content.ReadFromJsonAsync<GameDto>();
        async Task<HttpClient> JoinAsync()
        {
            var invite = await (await gm.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { }))
                .Content.ReadFromJsonAsync<PlayerInviteDto>();
            var c = await factory.CreateAuthenticatedClientAsync($"cd-p-{Guid.NewGuid()}@test.com");
            await c.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });
            return c;
        }
        var p1 = await JoinAsync();
        var p2 = await JoinAsync();
        return (gm, p1, p2, game!.Id);
    }

    private static async Task<Guid> CreateCharacterAsync(HttpClient gm, HttpClient player, Guid gameId)
    {
        var tpl = await (await gm.PostAsJsonAsync("/api/templates", new { yaml = CharacterTemplate }))
            .Content.ReadFromJsonAsync<TemplateDto>();
        await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId = tpl!.Id });
        var dto = await (await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId = tpl.Id }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        return dto!.Id;
    }

    [Fact]
    public async Task Owner_CanDeleteOwnCharacter()
    {
        var (gm, p1, _, gameId) = await SetupTwoPlayersAsync();
        var id = await CreateCharacterAsync(gm, p1, gameId);

        var resp = await p1.DeleteAsync($"/api/games/{gameId}/sheets/{id}");

        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task OtherPlayer_CannotDeleteCharacter()
    {
        var (gm, p1, p2, gameId) = await SetupTwoPlayersAsync();
        var id = await CreateCharacterAsync(gm, p1, gameId);

        var resp = await p2.DeleteAsync($"/api/games/{gameId}/sheets/{id}");

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Gm_CanDeleteAnyCharacter()
    {
        var (gm, p1, _, gameId) = await SetupTwoPlayersAsync();
        var id = await CreateCharacterAsync(gm, p1, gameId);

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/sheets/{id}");

        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
