using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Xunit;

namespace HeistLog.Tests.Sheets;

// Character data must never reach the observers SignalR group; crew data still must.
public class CharacterBroadcastScopeTests(RecordingHubFactory factory)
    : IClassFixture<RecordingHubFactory>
{
    private static string Yaml(string sheetType) => $$"""
        meta: { game: HeistLog, sheet_type: {{sheetType}}, version: "1.0" }
        sections:
          - id: header
            fields:
              - { id: name, label: NAME, type: text }
        """;

    private async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupAsync()
    {
        var gm = await factory.CreateAuthenticatedClientAsync($"bs-gm-{Guid.NewGuid()}@test.com");
        var game = await (await gm.PostAsJsonAsync("/api/games", new { name = $"G_{Guid.NewGuid()}", description = (string?)null }))
            .Content.ReadFromJsonAsync<GameDto>();
        var invite = await (await gm.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { }))
            .Content.ReadFromJsonAsync<PlayerInviteDto>();
        var p = await factory.CreateAuthenticatedClientAsync($"bs-p-{Guid.NewGuid()}@test.com");
        await p.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });
        return (gm, p, game.Id);
    }

    private static async Task<Guid> UploadAsync(HttpClient c, string sheetType) =>
        (await (await c.PostAsJsonAsync("/api/templates", new { yaml = Yaml(sheetType) }))
            .Content.ReadFromJsonAsync<TemplateDto>())!.Id;

    private bool SentToObservers(Guid gameId, string method) =>
        factory.Hub.Sends.Any(s => s.Method == method && s.Target == $"group:game:{gameId}:observers");

    private bool SentToPlayers(Guid gameId, string method) =>
        factory.Hub.Sends.Any(s => s.Method == method && s.Target == $"group:game:{gameId}:players");

    [Fact]
    public async Task CharacterPublicNote_NotSentToObservers()
    {
        var (gm, player, gameId) = await SetupAsync();
        var templateId = await UploadAsync(gm, "character");
        await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });
        var sheet = await (await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/sheets/{sheet!.Id}/notes",
            new { content = "secret plan", visibility = "Public" });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        SentToPlayers(gameId, "SheetNoteAdded").Should().BeTrue();
        SentToObservers(gameId, "SheetNoteAdded").Should().BeFalse();
    }

    [Fact]
    public async Task CharacterFieldPatchAndCreate_NotSentToObservers()
    {
        var (gm, player, gameId) = await SetupAsync();
        var templateId = await UploadAsync(gm, "character");
        await gm.PostAsJsonAsync($"/api/games/{gameId}/playbooks", new { templateId });
        var sheet = await (await player.PostAsJsonAsync($"/api/games/{gameId}/characters", new { templateId }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        var resp = await player.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{sheet!.Id}/fields",
            new { fieldPath = "name", value = "Silver" });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);

        SentToPlayers(gameId, "SheetFieldUpdated").Should().BeTrue();
        SentToObservers(gameId, "SheetFieldUpdated").Should().BeFalse();
        SentToObservers(gameId, "SheetInstanceCreated").Should().BeFalse();
    }

    [Fact]
    public async Task CrewPublicNote_StillSentToObservers()
    {
        var (gm, _, gameId) = await SetupAsync();
        var templateId = await UploadAsync(gm, "crew");
        var sheet = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
                new { templateId, ownerType = "crew", ownerId = (string?)null }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets/{sheet!.Id}/notes",
            new { content = "crew note", visibility = "Public" });

        SentToObservers(gameId, "SheetNoteAdded").Should().BeTrue();
    }
}
