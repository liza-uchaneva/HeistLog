using System.Net.Http.Headers;
using System.Net.Http.Json;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Factions;

// Shared setup for the faction tests: a game with a GM and one player.
internal static class FactionTestKit
{
    public static async Task<(HttpClient gm, HttpClient player, Guid gameId)> SetupGameAsync(TestWebApplicationFactory factory)
    {
        var gm = await factory.CreateAuthenticatedClientAsync($"fac-gm-{Guid.NewGuid()}@test.com");
        var game = await (await gm.PostAsJsonAsync("/api/games",
                new { name = $"Factions_{Guid.NewGuid()}", description = (string?)null }))
            .Content.ReadFromJsonAsync<GameDto>();
        var invite = await (await gm.PostAsJsonAsync($"/api/games/{game!.Id}/invites", new { }))
            .Content.ReadFromJsonAsync<PlayerInviteDto>();
        var player = await factory.CreateAuthenticatedClientAsync($"fac-p-{Guid.NewGuid()}@test.com");
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });
        return (gm, player, game.Id);
    }

    public static string Url(Guid gameId, string rest = "") => $"/api/games/{gameId}/factions{rest}";

    public static async Task<FactionResultBody> CreateAsync(HttpClient gm, Guid gameId, string name, bool hidden = false)
    {
        var resp = await gm.PostAsJsonAsync(Url(gameId), new { name, description = (string?)null });
        resp.EnsureSuccessStatusCode();
        var f = (await resp.Content.ReadFromJsonAsync<FactionDto>())!;
        if (hidden)
            (await gm.PatchAsJsonAsync(Url(gameId, $"/{f.Id}/visibility"), new { isHiddenFromPlayers = true }))
                .EnsureSuccessStatusCode();
        return new FactionResultBody(f.Id, f.Name);
    }

    public static async Task<Guid> CreatePersonAsync(HttpClient gm, Guid gameId, string name, bool hidden = false)
    {
        var p = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/people", new { name, description = (string?)null }))
            .Content.ReadFromJsonAsync<PersonDto>())!;
        if (hidden)
            (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{p.Id}/visibility", new { isHiddenFromPlayers = true }))
                .EnsureSuccessStatusCode();
        return p.Id;
    }

    public static async Task<FactionDto> GetAsync(HttpClient c, Guid gameId, Guid id) =>
        (await c.GetFromJsonAsync<FactionDto>(Url(gameId, $"/{id}")))!;

    public static MultipartFormDataContent Jpeg()
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(new byte[] { 0xFF, 0xD8, 0xFF });
        file.Headers.ContentType = MediaTypeHeaderValue.Parse("image/jpeg");
        content.Add(file, "image", "photo.jpg");
        return content;
    }

    public static bool Sent(RecordingHubContext hub, int since, Guid gameId, string group, string method) =>
        hub.Sends.Skip(since).Any(s => s.Method == method && s.Target == $"group:game:{gameId}:{group}");
}

internal record FactionResultBody(Guid Id, string Name);
