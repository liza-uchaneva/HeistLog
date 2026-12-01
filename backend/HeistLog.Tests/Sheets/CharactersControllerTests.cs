using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class CharactersControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private const string CharacterTemplate = """
        meta: { game: HeistLog, sheet_type: character, version: "1.0" }
        sections:
          - id: header
            fields:
              - { id: name, label: NAME, type: text }
        """;

    private async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupAsync(string gm, string player)
    {
        var gmc = await factory.CreateAuthenticatedClientAsync(gm);
        var game = await (await gmc.PostAsJsonAsync("/api/games", new { name = $"G_{Guid.NewGuid()}", description = (string?)null }))
            .Content.ReadFromJsonAsync<GameDto>();
        var invite = await (await gmc.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { }))
            .Content.ReadFromJsonAsync<PlayerInviteDto>();
        var pc = await factory.CreateAuthenticatedClientAsync(player);
        await pc.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });
        return (gmc, pc, game.Id);
    }

    private static async Task<Guid> AddPlaybookAsync(HttpClient gm, Guid gameId)
    {
        var tpl = await (await gm.PostAsJsonAsync("/api/templates", new { yaml = CharacterTemplate }))
            .Content.ReadFromJsonAsync<TemplateDto>();
        var pb = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId = tpl!.Id }))
            .Content.ReadFromJsonAsync<PlaybookDto>();
        return pb!.TemplateId;
    }

    [Fact]
    public async Task CreateCharacter_FromPlaybook_201()
    {
        var (gm, player, gameId) = await SetupAsync("ch-ok-gm@test.com", "ch-ok-p@test.com");
        var templateId = await AddPlaybookAsync(gm, gameId);

        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<SheetInstanceDto>();
        dto!.OwnerType.Should().Be("character");
    }

    [Fact]
    public async Task CreateCharacter_ByGm_403()
    {
        var (gm, _, gameId) = await SetupAsync("ch-gm-gm@test.com", "ch-gm-p@test.com");
        var templateId = await AddPlaybookAsync(gm, gameId);

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId });

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateCharacter_TemplateNotInPlaybookSet_400()
    {
        var (gm, player, gameId) = await SetupAsync("ch-nopb-gm@test.com", "ch-nopb-p@test.com");
        // Uploaded but NOT added to the game's playbook set.
        var tpl = await (await gm.PostAsJsonAsync("/api/templates", new { yaml = CharacterTemplate }))
            .Content.ReadFromJsonAsync<TemplateDto>();

        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId = tpl!.Id });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCharacter_SecondForSamePlayer_400()
    {
        var (gm, player, gameId) = await SetupAsync("ch-dup-gm@test.com", "ch-dup-p@test.com");
        var templateId = await AddPlaybookAsync(gm, gameId);
        (await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId }))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId });

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateCharacter_NonParticipant_403()
    {
        var (gm, _, gameId) = await SetupAsync("ch-np-gm@test.com", "ch-np-p@test.com");
        var templateId = await AddPlaybookAsync(gm, gameId);
        var stranger = await factory.CreateAuthenticatedClientAsync("ch-stranger@test.com");

        var resp = await stranger.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId });

        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
