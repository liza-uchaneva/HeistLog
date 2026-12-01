using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Xunit;

namespace HeistLog.Tests.Sheets;

public class SheetsControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private const string SmallTemplate = """
        meta: { game: HeistLog, sheet_type: reference, version: "1.0" }
        sections:
          - id: status
            fields:
              - { id: level, label: LEVEL, type: track, max: 4 }
              - { id: state, label: STATE, type: radio, options: [Idle, Busy] }
        """;

    private async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupGameAsync(string gm, string player)
    {
        var gmc = await factory.CreateAuthenticatedClientAsync(gm);
        var gameResp = await gmc.PostAsJsonAsync("/api/games", new { name = $"S_{Guid.NewGuid()}", description = (string?)null });
        gameResp.EnsureSuccessStatusCode();
        var game = await gameResp.Content.ReadFromJsonAsync<GameDto>();

        var invite = await (await gmc.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { }))
            .Content.ReadFromJsonAsync<PlayerInviteDto>();
        var pc = await factory.CreateAuthenticatedClientAsync(player);
        await pc.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        return (gmc, pc, game.Id);
    }

    private static async Task<Guid> UploadAsync(HttpClient c)
    {
        var resp = await c.PostAsJsonAsync("/api/templates", new { yaml = SmallTemplate });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<TemplateDto>();
        return dto!.Id;
    }

    [Fact]
    public async Task UploadTemplate_InvalidYaml_Returns400()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("sheet-badyaml@test.com");
        var resp = await gm.PostAsJsonAsync("/api/templates",
            new { yaml = "meta: { game: g, sheet_type: crew }\nsections: [ { id: s, fields: [ { id: x, type: bogus } ] } ]" });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateSheet_AsGm_201_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync("sheet-cr-gm@test.com", "sheet-cr-p@test.com");
        var templateId = await UploadAsync(gm);

        var gmResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null });
        gmResp.StatusCode.Should().Be(HttpStatusCode.Created);

        var plResp = await player.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null });
        plResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PatchField_Valid_PersistsAndReturns200()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-pf-gm@test.com", "sheet-pf-p@test.com");
        var templateId = await UploadAsync(gm);
        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null })).Content.ReadFromJsonAsync<SheetInstanceDto>();

        var patch = await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst!.Id}/fields",
            new { fieldPath = "level", value = 3 });
        patch.StatusCode.Should().Be(HttpStatusCode.OK);

        var got = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{inst.Id}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        got!.Values.Should().ContainSingle(v => v.FieldPath == "level" && v.Value.GetInt32() == 3);
    }

    [Fact]
    public async Task PatchField_OutOfRange_Returns400()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-oor-gm@test.com", "sheet-oor-p@test.com");
        var templateId = await UploadAsync(gm);
        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null })).Content.ReadFromJsonAsync<SheetInstanceDto>();

        var patch = await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst!.Id}/fields",
            new { fieldPath = "level", value = 99 });
        patch.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PatchField_Player_BlockedUntilPlayersCanEdit()
    {
        var (gm, player, gameId) = await SetupGameAsync("sheet-pe-gm@test.com", "sheet-pe-p@test.com");
        var templateId = await UploadAsync(gm);
        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null })).Content.ReadFromJsonAsync<SheetInstanceDto>();

        var blocked = await player.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst!.Id}/fields",
            new { fieldPath = "level", value = 1 });
        blocked.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst.Id}/settings", new { playersCanEdit = true });

        var allowed = await player.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst.Id}/fields",
            new { fieldPath = "level", value = 1 });
        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PatchField_NullValue_DeletesValue()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-del-gm@test.com", "sheet-del-p@test.com");
        var templateId = await UploadAsync(gm);
        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null })).Content.ReadFromJsonAsync<SheetInstanceDto>();

        await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst!.Id}/fields", new { fieldPath = "level", value = 2 });
        await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{inst.Id}/fields", new { fieldPath = "level", value = (int?)null });

        var got = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{inst.Id}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        got!.Values.Should().NotContain(v => v.FieldPath == "level");
    }

    [Fact]
    public async Task CreateSheet_SeedsRepeatableItemDefaults()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-seed-gm@test.com", "sheet-seed-p@test.com");
        const string yaml = """
            meta: { game: HeistLog, sheet_type: reference, version: "1.0" }
            sections:
              - id: contacts_sec
                fields:
                  - id: contacts
                    type: repeatable
                    count: 3
                    item_fields:
                      - { id: marked, type: checkbox }
                      - { id: name, type: text }
                    items:
                      - { name: "Gagan, an academic" }
                      - { name: "Adikin, an occultist" }
            """;
        var tid = (await (await gm.PostAsJsonAsync("/api/templates", new { yaml }))
            .Content.ReadFromJsonAsync<TemplateDto>())!.Id;

        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId = tid, ownerType = "crew", ownerId = (string?)null }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        var got = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{inst!.Id}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        got!.Values.Should().Contain(v => v.FieldPath == "contacts[0].name" && v.Value.GetString() == "Gagan, an academic");
        got.Values.Should().Contain(v => v.FieldPath == "contacts[1].name" && v.Value.GetString() == "Adikin, an occultist");
    }

    [Fact]
    public async Task CreateSheet_SeedsClockAndTextTableDefaults()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-seed2-gm@test.com", "sheet-seed2-p@test.com");
        const string yaml = """
            meta: { game: HeistLog, sheet_type: reference, version: "1.0" }
            sections:
              - id: s
                fields:
                  - { id: healing, type: clock, segments: 4, default: 2 }
                  - id: notes_table
                    type: text-table
                    table_rows:
                      - id: r1
                        cells:
                          - { id: a, default: "Preset" }
                          - { id: b }
            """;
        var tid = (await (await gm.PostAsJsonAsync("/api/templates", new { yaml }))
            .Content.ReadFromJsonAsync<TemplateDto>())!.Id;

        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId = tid, ownerType = "crew", ownerId = (string?)null }))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        var got = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{inst!.Id}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();

        var healing = got!.Values.Single(v => v.FieldPath == "healing").Value;
        healing.ValueKind.Should().Be(System.Text.Json.JsonValueKind.Number);
        healing.GetInt32().Should().Be(2);
        got.Values.Should().Contain(v => v.FieldPath == "notes_table.r1.a" && v.Value.GetString() == "Preset");
        got.Values.Should().NotContain(v => v.FieldPath == "notes_table.r1.b");
    }

    [Fact]
    public async Task DeleteTemplate_InUse_Returns409()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-tu-gm@test.com", "sheet-tu-p@test.com");
        var templateId = await UploadAsync(gm);
        await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null });

        var resp = await gm.DeleteAsync($"/api/templates/{templateId}");
        resp.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task PreviewTemplate_ValidYaml_Returns200_AndPersistsNothing()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("tmpl-prev-ok@test.com");

        var resp = await gm.PostAsJsonAsync("/api/templates/preview", new { yaml = SmallTemplate });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadAsStringAsync();
        body.Should().Contain("\"sections\"");

        // Approach A: preview persists nothing → this user still owns zero templates.
        var list = await (await gm.GetAsync("/api/templates")).Content.ReadFromJsonAsync<List<TemplateDto>>();
        list!.Should().BeEmpty();
    }

    [Fact]
    public async Task PreviewTemplate_InvalidYaml_Returns400()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("tmpl-prev-bad@test.com");
        var resp = await gm.PostAsJsonAsync("/api/templates/preview",
            new { yaml = "meta: { game: g, sheet_type: crew }\nsections: [ { id: s, fields: [ { id: x, type: bogus } ] } ]" });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task BundledTemplates_List_ContainsReference()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("bundled-list@test.com");
        var list = await (await gm.GetAsync("/api/templates/bundled"))
            .Content.ReadFromJsonAsync<List<BundledTemplateDto>>();
        list.Should().NotBeNull();
        list!.Should().Contain(b => b.FileName == "heistlog-field-reference.yaml" && b.Game == "HeistLog");
    }

    [Fact]
    public async Task BundledTemplates_Download_ReturnsYaml()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("bundled-dl@test.com");
        var resp = await gm.GetAsync("/api/templates/bundled/heistlog-field-reference.yaml");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await resp.Content.ReadAsStringAsync();
        body.Should().Contain("game: HeistLog");
    }

    [Fact]
    public async Task BundledTemplates_Download_UnknownName_Returns404()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("bundled-404@test.com");
        var resp = await gm.GetAsync("/api/templates/bundled/nope.yaml");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateSheet_WithInitialValuesAndPlayersCanEdit_PersistsBoth()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-init-gm@test.com", "sheet-init-p@test.com");
        var templateId = await UploadAsync(gm);

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets", new
        {
            templateId,
            ownerType = "crew",
            ownerId = (string?)null,
            playersCanEdit = true,
            initialValues = new[] { new { fieldPath = "level", value = (object)2 } },
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<SheetInstanceDto>();
        dto!.PlayersCanEdit.Should().BeTrue();
        dto.Values.Should().ContainSingle(v => v.FieldPath == "level" && v.Value.GetInt32() == 2);
    }

    [Fact]
    public async Task CreateSheet_WithInvalidInitialValue_Returns400()
    {
        var (gm, _, gameId) = await SetupGameAsync("sheet-initbad-gm@test.com", "sheet-initbad-p@test.com");
        var templateId = await UploadAsync(gm);

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets", new
        {
            templateId,
            ownerType = "crew",
            ownerId = (string?)null,
            initialValues = new[] { new { fieldPath = "level", value = (object)99 } }, // max is 4
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<Guid> CreateCrewAsync(HttpClient gm, Guid gameId)
    {
        var templateId = await UploadAsync(gm);
        var inst = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets",
            new { templateId, ownerType = "crew", ownerId = (string?)null })).Content.ReadFromJsonAsync<SheetInstanceDto>();
        return inst!.Id;
    }

    [Fact]
    public async Task SheetNotes_AddPublic_VisibleToAllParticipants()
    {
        var (gm, player, gameId) = await SetupGameAsync("note-pub-gm@test.com", "note-pub-p@test.com");
        var instId = await CreateCrewAsync(gm, gameId);

        var add = await player.PostAsJsonAsync($"/api/games/{gameId}/sheets/{instId}/notes",
            new { content = "watch the Red Sashes", visibility = "Public" });
        add.StatusCode.Should().Be(HttpStatusCode.Created);

        var got = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{instId}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        got!.Notes.Should().ContainSingle(n => n.Content == "watch the Red Sashes" && n.AuthorDisplayName == "Test User");
    }

    [Fact]
    public async Task SheetNotes_Personal_OnlyVisibleToAuthor()
    {
        var (gm, player, gameId) = await SetupGameAsync("note-pers-gm@test.com", "note-pers-p@test.com");
        var instId = await CreateCrewAsync(gm, gameId);

        await player.PostAsJsonAsync($"/api/games/{gameId}/sheets/{instId}/notes",
            new { content = "secret", visibility = "Personal" });

        var gmView = await (await gm.GetAsync($"/api/games/{gameId}/sheets/{instId}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        gmView!.Notes.Should().NotContain(n => n.Content == "secret");

        var playerView = await (await player.GetAsync($"/api/games/{gameId}/sheets/{instId}"))
            .Content.ReadFromJsonAsync<SheetInstanceDto>();
        playerView!.Notes.Should().ContainSingle(n => n.Content == "secret");
    }

    [Fact]
    public async Task SheetNotes_Delete_NonAuthorNonGm_Forbidden_AuthorCan()
    {
        var (gm, player, gameId) = await SetupGameAsync("note-del-gm@test.com", "note-del-p@test.com");
        var instId = await CreateCrewAsync(gm, gameId);

        var note = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets/{instId}/notes",
            new { content = "gm note", visibility = "Public" })).Content.ReadFromJsonAsync<EntityNoteDto>();

        var del = await player.DeleteAsync($"/api/games/{gameId}/sheets/{instId}/notes/{note!.Id}");
        del.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var delAuthor = await gm.DeleteAsync($"/api/games/{gameId}/sheets/{instId}/notes/{note.Id}");
        delAuthor.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
