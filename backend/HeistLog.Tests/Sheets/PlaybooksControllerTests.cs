using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class PlaybooksControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private const string CharacterTemplate = """
        meta: { game: HeistLog, sheet_type: character, version: "1.0" }
        sections:
          - id: header
            fields:
              - { id: name, label: NAME, type: text }
        """;

    private const string CrewTemplate = """
        meta: { game: HeistLog, sheet_type: crew, version: "1.0" }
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

    private static async Task<Guid> UploadAsync(HttpClient c, string yaml)
    {
        var dto = await (await c.PostAsJsonAsync("/api/templates", new { yaml }))
            .Content.ReadFromJsonAsync<TemplateDto>();
        return dto!.Id;
    }

    [Fact]
    public async Task AddPlaybook_AsGm_201_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupAsync("pb-gm@test.com", "pb-p@test.com");
        var templateId = await UploadAsync(gm, CharacterTemplate);

        var gmResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });
        gmResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var templateId2 = await UploadAsync(gm, CharacterTemplate);
        var pResp = await player.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId = templateId2 });
        pResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AddPlaybook_NonCharacterTemplate_400()
    {
        var (gm, _, gameId) = await SetupAsync("pb-crew-gm@test.com", "pb-crew-p@test.com");
        var templateId = await UploadAsync(gm, CrewTemplate);

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ListPlaybooks_AsParticipant_ReturnsAdded()
    {
        var (gm, player, gameId) = await SetupAsync("pb-list-gm@test.com", "pb-list-p@test.com");
        var templateId = await UploadAsync(gm, CharacterTemplate);
        await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });

        var list = await (await player.GetAsync($"/api/games/{gameId}/playbooks"))
            .Content.ReadFromJsonAsync<List<PlaybookDto>>();

        list.Should().ContainSingle().Which.TemplateId.Should().Be(templateId);
    }

    [Fact]
    public async Task RemovePlaybook_AsGm_204()
    {
        var (gm, _, gameId) = await SetupAsync("pb-rm-gm@test.com", "pb-rm-p@test.com");
        var templateId = await UploadAsync(gm, CharacterTemplate);
        var pb = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId }))
            .Content.ReadFromJsonAsync<PlaybookDto>();

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/playbooks/{pb!.Id}");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteTemplate_UsedAsPlaybook_409()
    {
        var (gm, _, gameId) = await SetupAsync("pb-tdel-gm@test.com", "pb-tdel-p@test.com");
        var templateId = await UploadAsync(gm, CharacterTemplate);
        await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });

        var resp = await gm.DeleteAsync($"/api/templates/{templateId}");

        resp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
