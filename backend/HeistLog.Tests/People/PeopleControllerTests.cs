using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.People;

public class PeopleControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupGameAsync(
        string gmEmail, string playerEmail)
    {
        var gm = await factory.CreateAuthenticatedClientAsync(gmEmail);
        var gameResp = await gm.PostAsJsonAsync("/api/games",
            new { name = $"PeopleTest_{Guid.NewGuid()}", description = (string?)null });
        gameResp.EnsureSuccessStatusCode();
        var game = await gameResp.Content.ReadFromJsonAsync<GameDto>();

        var inviteResp = await gm.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        var player = await factory.CreateAuthenticatedClientAsync(playerEmail);
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        return (gm, player, game.Id);
    }

    private static object ValidPersonBody(string name = "Rook", string? desc = null)
        => new { name, description = desc };

    [Fact]
    public async Task GetPeople_WhenUnauthenticated_Returns401()
    {
        var client = factory.CreateClient();
        var resp = await client.GetAsync($"/api/games/{Guid.NewGuid()}/people");
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetPeople_WhenNotParticipant_Returns403()
    {
        var gm = await factory.CreateAuthenticatedClientAsync("people-get-403-gm@test.com");
        var gameResp = await gm.PostAsJsonAsync("/api/games",
            new { name = "G", description = (string?)null });
        var game = await gameResp.Content.ReadFromJsonAsync<GameDto>();

        var outsider = await factory.CreateAuthenticatedClientAsync("people-get-403-out@test.com");
        var resp = await outsider.GetAsync($"/api/games/{game!.Id}/people");
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetPeople_AsParticipant_Returns200()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-get-gm@test.com", "people-get-p@test.com");
        var resp = await gm.GetAsync($"/api/games/{gameId}/people");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var people = await resp.Content.ReadFromJsonAsync<PersonDto[]>();
        people.Should().BeEmpty();
    }

    [Fact]
    public async Task CreatePerson_AsGm_Returns201WithDto()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-create-gm@test.com", "people-create-p@test.com");

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "The Fence", description = "Buys stolen goods." });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.Name.Should().Be("The Fence");
        dto.Description.Should().Be("Buys stolen goods.");
        dto.IsHiddenFromPlayers.Should().BeFalse();
        dto.Notes.Should().BeEmpty();
        dto.LinkedClocks.Should().BeEmpty();
    }

    [Fact]
    public async Task CreatePerson_AsPlayer_Returns403()
    {
        var (_, player, gameId) = await SetupGameAsync("people-create403-gm@test.com", "people-create403-p@test.com");
        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody());
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreatePerson_BlankName_Returns400()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-blankname-gm@test.com", "people-blankname-p@test.com");
        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "", description = (string?)null });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetPeople_GmSeesHiddenEntities()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-vis-gm1@test.com", "people-vis-p1@test.com");

        await gm.PostAsJsonAsync($"/api/games/{gameId}/people", new { name = "Visible", description = (string?)null });

        var hiddenResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "Shadow", description = (string?)null });
        var shadow = await hiddenResp.Content.ReadFromJsonAsync<PersonDto>();
        await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{shadow!.Id}/visibility",
            new { isHiddenFromPlayers = true });

        var resp = await gm.GetAsync($"/api/games/{gameId}/people");
        var people = await resp.Content.ReadFromJsonAsync<PersonDto[]>();
        people!.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetPeople_PlayerDoesNotSeeHiddenEntities()
    {
        var (gm, player, gameId) = await SetupGameAsync("people-vis-gm2@test.com", "people-vis-p2@test.com");

        await gm.PostAsJsonAsync($"/api/games/{gameId}/people", new { name = "Visible", description = (string?)null });

        var hiddenResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "Shadow", description = (string?)null });
        var shadow = await hiddenResp.Content.ReadFromJsonAsync<PersonDto>();
        await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{shadow!.Id}/visibility",
            new { isHiddenFromPlayers = true });

        var resp = await player.GetAsync($"/api/games/{gameId}/people");
        var people = await resp.Content.ReadFromJsonAsync<PersonDto[]>();
        people!.Should().HaveCount(1);
        people[0].Name.Should().Be("Visible");
    }

    [Fact]
    public async Task UpdatePerson_AsGm_UpdatesNameAndDescription()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-update-gm@test.com", "people-update-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "Original", description = (string?)null });
        var created = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var resp = await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{created!.Id}",
            new { name = "Renamed", description = "New desc" });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.Name.Should().Be("Renamed");
        dto.Description.Should().Be("New desc");
    }

    [Fact]
    public async Task DeletePerson_AsGm_Returns204()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-del-gm@test.com", "people-del-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Doomed"));
        var created = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/people/{created!.Id}");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var listResp = await gm.GetAsync($"/api/games/{gameId}/people");
        var people = await listResp.Content.ReadFromJsonAsync<PersonDto[]>();
        people!.Should().BeEmpty();
    }

    [Fact]
    public async Task AddNote_AsParticipant_Returns201()
    {
        var (gm, player, gameId) = await SetupGameAsync("people-note-gm@test.com", "people-note-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Suspect"));
        var person = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var resp = await player.PostAsJsonAsync(
            $"/api/games/{gameId}/people/{person!.Id}/notes",
            new { content = "Suspicious behaviour", visibility = "Public" });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var note = await resp.Content.ReadFromJsonAsync<EntityNoteDto>();
        note!.Content.Should().Be("Suspicious behaviour");
        note.Visibility.Should().Be("Public");
    }


    [Fact]
    public async Task DeleteNote_ByNonAuthorPlayer_Returns403()
    {
        var (gm, player, gameId) = await SetupGameAsync("people-delnote-gm@test.com", "people-delnote-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Patsy"));
        var person = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var noteResp = await gm.PostAsJsonAsync(
            $"/api/games/{gameId}/people/{person!.Id}/notes",
            new { content = "GM note", visibility = "Public" });
        var note = await noteResp.Content.ReadFromJsonAsync<EntityNoteDto>();

        var resp = await player.DeleteAsync($"/api/games/{gameId}/people/{person.Id}/notes/{note!.Id}");
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task LinkClock_AsGm_AppearsInLinkedClocks()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-clock-gm@test.com", "people-clock-p@test.com");

        var personResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Target"));
        var person = await personResp.Content.ReadFromJsonAsync<PersonDto>();

        var clockResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Heat", segmentCount = 6, currentValue = 0, isVisibleToPlayers = true });
        var clock = await clockResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PostAsync(
            $"/api/games/{gameId}/people/{person!.Id}/clocks/{clock!.Id}", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.LinkedClocks.Should().HaveCount(1);
        dto.LinkedClocks[0].Name.Should().Be("Heat");
    }

    [Fact]
    public async Task UnlinkClock_AsGm_RemovesFromLinkedClocks()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-unlink-gm@test.com", "people-unlink-p@test.com");

        var personResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Enforcer"));
        var person = await personResp.Content.ReadFromJsonAsync<PersonDto>();

        var clockResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Suspicion", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        var clock = await clockResp.Content.ReadFromJsonAsync<ClockDto>();

        await gm.PostAsync($"/api/games/{gameId}/people/{person!.Id}/clocks/{clock!.Id}", null);

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/people/{person.Id}/clocks/{clock.Id}");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.LinkedClocks.Should().BeEmpty();
    }

    [Fact]
    public async Task UploadImage_AsGm_SetsImageUrl()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-img-gm@test.com", "people-img-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Icon"));
        var person = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var imageContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 0xFF, 0xD8, 0xFF });
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
        imageContent.Add(fileContent, "image", "photo.jpg");

        var resp = await gm.PostAsync($"/api/games/{gameId}/people/{person!.Id}/image", imageContent);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.ImageUrl.Should().StartWith($"{factory.StorageBaseUrl}/uploads/{gameId}/{person.Id}-");
    }

    [Fact]
    public async Task DeleteImage_AsGm_ClearsImageUrl()
    {
        var (gm, _, gameId) = await SetupGameAsync("people-delimg-gm@test.com", "people-delimg-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Profile"));
        var person = await createResp.Content.ReadFromJsonAsync<PersonDto>();

        var imageContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(new byte[] { 0xFF, 0xD8, 0xFF });
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
        imageContent.Add(fileContent, "image", "photo.jpg");
        await gm.PostAsync($"/api/games/{gameId}/people/{person!.Id}/image", imageContent);

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/people/{person.Id}/image");

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PersonDto>();
        dto!.ImageUrl.Should().BeNull();
    }

    [Fact]
    public async Task GetPeople_PlayerDoesNotSeeLinkedHiddenClock()
    {
        var (gm, player, gameId) = await SetupGameAsync(
            "people-linkclock-gm@test.com", "people-linkclock-p@test.com");

        // Create a person
        var personResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/people",
            new { name = "Marcus", description = (string?)null });
        var person = await personResp.Content.ReadFromJsonAsync<PersonDto>();

        // Create a visible clock and link it
        var visClockResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "VisiClock", segmentCount = 4, currentValue = 0,
                  isVisibleToPlayers = true, isTemporary = false });
        var visClock = await visClockResp.Content.ReadFromJsonAsync<ClockDto>();
        await gm.PostAsync($"/api/games/{gameId}/people/{person!.Id}/clocks/{visClock!.Id}", null);

        // Create a hidden clock and link it
        var hidClockResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "HidClock", segmentCount = 6, currentValue = 0,
                  isVisibleToPlayers = false, isTemporary = false });
        var hidClock = await hidClockResp.Content.ReadFromJsonAsync<ClockDto>();
        await gm.PostAsync($"/api/games/{gameId}/people/{person.Id}/clocks/{hidClock!.Id}", null);

        // GM sees both linked clocks
        var gmPeople = await (await gm.GetAsync($"/api/games/{gameId}/people"))
            .Content.ReadFromJsonAsync<PersonDto[]>();
        gmPeople![0].LinkedClocks.Should().HaveCount(2);

        // Player sees only the visible clock
        var playerPeople = await (await player.GetAsync($"/api/games/{gameId}/people"))
            .Content.ReadFromJsonAsync<PersonDto[]>();
        playerPeople![0].LinkedClocks.Should().HaveCount(1);
        playerPeople[0].LinkedClocks[0].Name.Should().Be("VisiClock");
    }

    private static MultipartFormDataContent JpegOfSize(int bytes)
    {
        var data = new byte[bytes];
        data[0] = 0xFF; data[1] = 0xD8; data[2] = 0xFF;
        var file = new ByteArrayContent(data);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
        var form = new MultipartFormDataContent();
        form.Add(file, "image", "photo.jpg");
        return form;
    }

    [Fact]
    public async Task UploadImage_Over5MB_400()
    {
        var (gm, _, gameId) = await SetupGameAsync("ppl-big-gm@test.com", "ppl-big-p@test.com");
        var created = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Huge")))
            .Content.ReadFromJsonAsync<PersonDto>();

        var resp = await gm.PostAsync($"/api/games/{gameId}/people/{created!.Id}/image", JpegOfSize(5 * 1024 * 1024 + 1));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await resp.Content.ReadAsStringAsync()).Should().Contain("5 MB");
    }

    [Fact]
    public async Task UploadImage_Exactly5MB_200()
    {
        var (gm, _, gameId) = await SetupGameAsync("ppl-max-gm@test.com", "ppl-max-p@test.com");
        var created = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/people", ValidPersonBody("Max")))
            .Content.ReadFromJsonAsync<PersonDto>();

        var resp = await gm.PostAsync($"/api/games/{gameId}/people/{created!.Id}/image", JpegOfSize(5 * 1024 * 1024));

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
