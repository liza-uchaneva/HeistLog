using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Places;

public class PlacesControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupGameAsync(
        string gmEmail, string playerEmail)
    {
        var gm = await factory.CreateAuthenticatedClientAsync(gmEmail);
        var gameResp = await gm.PostAsJsonAsync("/api/games",
            new { name = $"PlaceTest_{Guid.NewGuid()}", description = (string?)null });
        var game = await gameResp.Content.ReadFromJsonAsync<GameDto>();
        var inviteResp = await gm.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();
        var player = await factory.CreateAuthenticatedClientAsync(playerEmail);
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });
        return (gm, player, game.Id);
    }

    [Fact]
    public async Task CreatePlace_AsGm_Returns201()
    {
        var (gm, _, gameId) = await SetupGameAsync("places-create-gm@test.com", "places-create-p@test.com");
        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "The Docks", description = "Where ships offload cargo." });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<PlaceDto>();
        dto!.Name.Should().Be("The Docks");
    }

    [Fact]
    public async Task CreatePlace_AsPlayer_Returns403()
    {
        var (_, player, gameId) = await SetupGameAsync("places-403-gm@test.com", "places-403-p@test.com");
        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "Illicit", description = (string?)null });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetPlaces_PlayerDoesNotSeeHiddenPlaces()
    {
        var (gm, player, gameId) = await SetupGameAsync("places-vis-gm@test.com", "places-vis-p@test.com");
        await gm.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "Visible", description = (string?)null });

        var hiddenResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "Secret", description = (string?)null });
        var secret = await hiddenResp.Content.ReadFromJsonAsync<PlaceDto>();
        await gm.PatchAsJsonAsync($"/api/games/{gameId}/places/{secret!.Id}/visibility",
            new { isHiddenFromPlayers = true });

        var resp = await player.GetAsync($"/api/games/{gameId}/places");
        var places = await resp.Content.ReadFromJsonAsync<PlaceDto[]>();
        places!.Should().HaveCount(1);
        places[0].Name.Should().Be("Visible");
    }

    [Fact]
    public async Task DeletePlace_AsGm_Returns204()
    {
        var (gm, _, gameId) = await SetupGameAsync("places-del-gm@test.com", "places-del-p@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "Abandoned Warehouse", description = (string?)null });
        var place = await createResp.Content.ReadFromJsonAsync<PlaceDto>();

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/places/{place!.Id}");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task LinkClock_AsGm_AppearsInLinkedClocks()
    {
        var (gm, _, gameId) = await SetupGameAsync("places-clock-gm@test.com", "places-clock-p@test.com");

        var placeResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/places",
            new { name = "Safe House", description = (string?)null });
        var place = await placeResp.Content.ReadFromJsonAsync<PlaceDto>();

        var clockResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Burn Timer", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        var clock = await clockResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PostAsync(
            $"/api/games/{gameId}/places/{place!.Id}/clocks/{clock!.Id}", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await resp.Content.ReadFromJsonAsync<PlaceDto>();
        dto!.LinkedClocks.Should().HaveCount(1);
        dto.LinkedClocks[0].Name.Should().Be("Burn Timer");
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
        var (gm, _, gameId) = await SetupGameAsync("places-big-gm@test.com", "places-big-p@test.com");
        var created = await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Huge", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>();

        var resp = await gm.PostAsync($"/api/games/{gameId}/places/{created!.Id}/image", JpegOfSize(5 * 1024 * 1024 + 1));

        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await resp.Content.ReadAsStringAsync()).Should().Contain("5 MB");
    }
}
