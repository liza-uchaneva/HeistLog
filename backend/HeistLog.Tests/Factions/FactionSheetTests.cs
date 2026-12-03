using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionSheetTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private const string FactionYaml = """
        meta: { game: HeistLog, sheet_type: faction, version: "1.0" }
        sections:
          - id: main
            fields:
              - { id: turf, label: TURF, type: text }
              - { id: tier, label: TIER, type: clock, segments: 4 }
        """;

    private const string FactionYamlNoTier = """
        meta: { game: HeistLog, sheet_type: faction, version: "1.0" }
        sections:
          - id: main
            fields:
              - { id: turf, label: TURF, type: text }
        """;

    private const string FactionYamlTurfIsClock = """
        meta: { game: HeistLog, sheet_type: faction, version: "1.0" }
        sections:
          - id: main
            fields:
              - { id: turf, label: TURF, type: clock, segments: 4 }
        """;

    private const string CrewYaml = """
        meta: { game: HeistLog, sheet_type: crew, version: "1.0" }
        sections:
          - id: main
            fields:
              - { id: name, label: NAME, type: text }
        """;

    private static async Task<Guid> UploadAsync(HttpClient gm, string yaml)
    {
        var resp = await gm.PostAsJsonAsync("/api/templates", new { yaml });
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<TemplateDto>())!.Id;
    }

    private static Task<HttpResponseMessage> SetTemplate(HttpClient c, Guid gameId, Guid templateId) =>
        c.PutAsJsonAsync(Url(gameId, "/template"), new { templateId });

    private static Task<HttpResponseMessage> Patch(HttpClient c, Guid gameId, Guid sheetId, string path, object? value) =>
        c.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{sheetId}/fields", new { fieldPath = path, value });

    private static async Task<SheetInstanceDto> SheetAsync(HttpClient c, Guid gameId, Guid sheetId) =>
        (await c.GetFromJsonAsync<SheetInstanceDto>($"/api/games/{gameId}/sheets/{sheetId}"))!;

    [Fact]
    public async Task SetTemplate_CreatesSheetsForExistingFactions()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).StatusCode.Should().Be(HttpStatusCode.OK);

        var dto = await GetAsync(gm, gameId, f.Id);
        dto.SheetId.Should().NotBeNull();
        var sheet = await SheetAsync(gm, gameId, dto.SheetId!.Value);
        sheet.OwnerType.Should().Be("faction");
        sheet.OwnerId.Should().Be(f.Id.ToString());
        sheet.PlayersCanEdit.Should().BeFalse();

        var tpl = await gm.GetFromJsonAsync<FactionTemplateDto>(Url(gameId, "/template"));
        tpl!.Name.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetTemplate_NoneSet_204()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await gm.GetAsync(Url(gameId, "/template"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CreateFaction_WithTemplate_GetsSheet()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await GetAsync(gm, gameId, f.Id)).SheetId.Should().NotBeNull();
    }

    [Fact]
    public async Task SetTemplate_CrewTemplate_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, CrewYaml))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SetTemplate_AsPlayer_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var tpl = await UploadAsync(gm, FactionYaml);
        (await SetTemplate(player, gameId, tpl)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Replace_KeepsMatchingValues_DropsRemoved()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        (await Patch(gm, gameId, sheetId, "turf", "Docks")).EnsureSuccessStatusCode();
        (await Patch(gm, gameId, sheetId, "tier", 2)).EnsureSuccessStatusCode();

        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYamlNoTier))).EnsureSuccessStatusCode();

        var sheet = await SheetAsync(gm, gameId, sheetId);
        sheet.Values.Select(v => v.FieldPath).Should().Equal("turf");
        sheet.Values.Single().Value.GetString().Should().Be("Docks");
        sheet.SchemaJson.Should().NotContain("tier");
    }

    [Fact]
    public async Task Replace_FieldTypeChanged_DropsValueNoCrash()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        (await Patch(gm, gameId, sheetId, "turf", "Docks")).EnsureSuccessStatusCode();

        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYamlTurfIsClock))).StatusCode.Should().Be(HttpStatusCode.OK);
        (await SheetAsync(gm, gameId, sheetId)).Values.Should().BeEmpty();
    }

    [Fact]
    public async Task HiddenFactionSheet_PlayerGet_404_AndNotInList()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;

        (await player.GetAsync($"/api/games/{gameId}/sheets/{sheetId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        var list = await player.GetFromJsonAsync<List<SheetInstanceSummaryDto>>($"/api/games/{gameId}/sheets");
        list!.Should().NotContain(s => s.Id == sheetId);
        (await player.PostAsJsonAsync($"/api/games/{gameId}/sheets/{sheetId}/notes", new { content = "x", visibility = "Public" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task FactionSheet_PlayerPatch_403()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        (await Patch(player, gameId, sheetId, "turf", "Docks")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task FactionSheet_GmPatch_200()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        (await Patch(gm, gameId, sheetId, "turf", "Docks")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task FactionSheet_PlayersCanEdit_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/sheets/{sheetId}/settings", new { playersCanEdit = true }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task HiddenFactionSheetPatch_BroadcastGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        var sheetId = (await GetAsync(gm, gameId, f.Id)).SheetId!.Value;
        var since = factory.Hub.Sends.Count;
        (await Patch(gm, gameId, sheetId, "turf", "Docks")).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "SheetFieldUpdated").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "SheetFieldUpdated").Should().BeFalse();
    }

    [Fact]
    public async Task DeleteTemplateInUseByFactions_Refused()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var tpl = await UploadAsync(gm, FactionYaml);
        (await SetTemplate(gm, gameId, tpl)).EnsureSuccessStatusCode();
        (await gm.DeleteAsync($"/api/templates/{tpl}")).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task DeleteFaction_WithEverything_CleansUp()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        (await SetTemplate(gm, gameId, await UploadAsync(gm, FactionYaml))).EnsureSuccessStatusCode();
        var a = await CreateAsync(gm, gameId, "A");
        var b = await CreateAsync(gm, gameId, "B");
        await HeistLog.Tests.Links.EntityLinkTests.CreateLinkIdAsync(gm, gameId, a.Id, b.Id, "one");
        await HeistLog.Tests.Links.EntityLinkTests.CreateLinkIdAsync(gm, gameId, b.Id, a.Id, "two");
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        (await gm.PostAsync(Url(gameId, $"/{a.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();
        var sheetId = (await GetAsync(gm, gameId, a.Id)).SheetId!.Value;
        (await Patch(gm, gameId, sheetId, "turf", "Docks")).EnsureSuccessStatusCode();
        (await gm.PostAsJsonAsync($"/api/games/{gameId}/sheets/{sheetId}/notes", new { content = "n", visibility = "Public" }))
            .EnsureSuccessStatusCode();
        var withImage = await (await gm.PostAsync(Url(gameId, $"/{a.Id}/image"), Jpeg())).Content.ReadFromJsonAsync<FactionDto>();
        var imageKey = withImage!.ImageUrl![(factory.StorageBaseUrl.Length + 1)..];
        (await ObjectExists(imageKey)).Should().BeTrue();

        (await gm.DeleteAsync(Url(gameId, $"/{a.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var bDto = await GetAsync(gm, gameId, b.Id);
        bDto.Links.Should().BeEmpty();
        (await gm.GetAsync($"/api/games/{gameId}/sheets/{sheetId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ObjectExists(imageKey)).Should().BeFalse();
    }

    private async Task<bool> ObjectExists(string key)
    {
        try
        {
            await factory.S3.GetObjectMetadataAsync(TestWebApplicationFactory.Bucket, key);
            return true;
        }
        catch (Amazon.S3.AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return false; }
    }
}
