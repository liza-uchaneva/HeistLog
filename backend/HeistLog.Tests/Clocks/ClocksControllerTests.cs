using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Clocks;

public class ClocksControllerTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task<(System.Net.Http.HttpClient gmClient, Guid gameId)> CreateGameAsGmAsync(string email)
    {
        var client = await factory.CreateAuthenticatedClientAsync(email);
        var resp = await client.PostAsJsonAsync("/api/games",
            new { name = $"ClockTestGame_{Guid.NewGuid()}", description = (string?)null });
        resp.EnsureSuccessStatusCode();
        var game = await resp.Content.ReadFromJsonAsync<GameDto>();
        return (client, game!.Id);
    }

    private static object ValidCreateBody(string name = "Hunting Clock", int segments = 6,
        int current = 0, bool visible = true)
        => new { name, segmentCount = segments, currentValue = current, isVisibleToPlayers = visible };

    // ── auth ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateClock_WhenUnauthenticated_Returns401()
    {
        var client = factory.CreateClient();
        var resp = await client.PostAsJsonAsync($"/api/games/{Guid.NewGuid()}/clocks",
            ValidCreateBody());
        resp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ── authorization ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateClock_WhenNotGm_Returns403()
    {
        var (_, gameId) = await CreateGameAsGmAsync("clock-auth-gm@test.com");
        var nonParticipant = await factory.CreateAuthenticatedClientAsync("clock-auth-other@test.com");

        var resp = await nonParticipant.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            ValidCreateBody());
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateClock_AsPlayer_Returns403()
    {
        // Create game as GM, then join as a Player via invite, then try to create a clock
        var (gm, gameId) = await CreateGameAsGmAsync("clock-player-403-gm@test.com");

        var inviteResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/invites", new { });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        var player = await factory.CreateAuthenticatedClientAsync("clock-player-403-p@test.com");
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        var resp = await player.PostAsJsonAsync($"/api/games/{gameId}/clocks", ValidCreateBody());
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ── create ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateClock_AsGm_Returns201WithDto()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-create@test.com");

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Alarm Clock", segmentCount = 6, currentValue = 2, isVisibleToPlayers = true });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<ClockDto>();
        dto.Should().NotBeNull();
        dto!.Name.Should().Be("Alarm Clock");
        dto.SegmentCount.Should().Be(6);
        dto.CurrentValue.Should().Be(2);
        dto.IsVisibleToPlayers.Should().BeTrue();
        dto.GameId.Should().Be(gameId);
    }

    [Fact]
    public async Task CreateClock_WithInvalidSegmentCount_Returns400()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-invalidseg@test.com");
        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Bad", segmentCount = 7, currentValue = 0, isVisibleToPlayers = true });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateClock_WithBlankName_Returns400()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-blankname@test.com");
        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── increment / decrement ─────────────────────────────────────────────────

    [Fact]
    public async Task IncrementClock_AsGm_IncrementsValue()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-increment@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Timer", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PatchAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}/increment", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.CurrentValue.Should().Be(1);
    }

    [Fact]
    public async Task IncrementClock_AtMax_ClampsToMax()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-clampmax@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Full", segmentCount = 4, currentValue = 4, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PatchAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}/increment", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.CurrentValue.Should().Be(4);
    }

    [Fact]
    public async Task DecrementClock_AsGm_DecrementsValue()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-decrement@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Fuse", segmentCount = 6, currentValue = 3, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PatchAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}/decrement", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.CurrentValue.Should().Be(2);
    }

    [Fact]
    public async Task DecrementClock_AtZero_ClampsToZero()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-clampzero@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Empty", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PatchAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}/decrement", null);

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.CurrentValue.Should().Be(0);
    }

    // ── update ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateClock_AsGm_UpdatesAllFields()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-update@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Original", segmentCount = 6, currentValue = 2, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.PatchAsJsonAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}",
            new { name = "Renamed", segmentCount = 8, currentValue = 3, isVisibleToPlayers = false });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.Name.Should().Be("Renamed");
        updated.SegmentCount.Should().Be(8);
        updated.CurrentValue.Should().Be(3);
        updated.IsVisibleToPlayers.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateClock_SegmentCountBelowCurrentValue_ClampsCurrentValue()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-clampupdate@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "BigClock", segmentCount = 8, currentValue = 6, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        // Shrink to 4 segments while keeping currentValue=6 (exceeds new segmentCount).
        // On PATCH, currentValue is clamped (not rejected) — result should be 4.
        var resp = await gm.PatchAsJsonAsync(
            $"/api/games/{gameId}/clocks/{clock!.Id}",
            new { name = "BigClock", segmentCount = 4, currentValue = 6, isVisibleToPlayers = true });

        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await resp.Content.ReadFromJsonAsync<ClockDto>();
        updated!.CurrentValue.Should().Be(4);
    }

    // ── delete ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteClock_AsGm_Returns204()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-delete@test.com");
        var createResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Doomed", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        var clock = await createResp.Content.ReadFromJsonAsync<ClockDto>();

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/clocks/{clock!.Id}");

        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    // ── visibility filtering in GetGame ───────────────────────────────────────

    [Fact]
    public async Task GetGame_GmSeesHiddenAndVisibleClocks()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-visibility-gm@test.com");

        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Visible", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true });
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Hidden", segmentCount = 6, currentValue = 0, isVisibleToPlayers = false });

        var detail = await (await gm.GetAsync($"/api/games/{gameId}"))
            .Content.ReadFromJsonAsync<GameDetailDto>();

        detail!.Clocks.Should().HaveCount(2);
        detail.Clocks.Should().Contain(c => c.Name == "Visible");
        detail.Clocks.Should().Contain(c => c.Name == "Hidden");
    }

    [Fact]
    public async Task GetGame_PlayerSeesOnlyVisibleClocks()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-visibility-gm2@test.com");

        // Create one visible and one hidden clock
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "PublicClock", segmentCount = 4, currentValue = 1, isVisibleToPlayers = true });
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "SecretClock", segmentCount = 6, currentValue = 0, isVisibleToPlayers = false });

        // GM generates invite; player consumes it
        var inviteResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/invites", new { });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        var player = await factory.CreateAuthenticatedClientAsync("clock-visibility-player@test.com");
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        // Player fetches game detail
        var detail = await (await player.GetAsync($"/api/games/{gameId}"))
            .Content.ReadFromJsonAsync<GameDetailDto>();

        detail!.Clocks.Should().HaveCount(1);
        detail.Clocks[0].Name.Should().Be("PublicClock");
    }

    // ── IsTemporary ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateClock_WithIsTemporaryTrue_ReturnsIsTemporaryTrue()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-temporary-create@test.com");

        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Scene Clock", segmentCount = 4, currentValue = 0,
                  isVisibleToPlayers = true, isTemporary = true });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<ClockDto>();
        dto!.IsTemporary.Should().BeTrue();
    }

    [Fact]
    public async Task CreateClock_WhenIsTemporaryOmitted_DefaultsToFalse()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-temporary-default@test.com");

        // Omit isTemporary entirely — should default to false
        var resp = await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Permanent", segmentCount = 6, currentValue = 0,
                  isVisibleToPlayers = true });

        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await resp.Content.ReadFromJsonAsync<ClockDto>();
        dto!.IsTemporary.Should().BeFalse();
    }

    // ── DeleteTemporary ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteTemporary_AsGm_DeletesOnlyTemporaryClocks()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-del-temp-gm@test.com");

        // Create one permanent and two temporary clocks
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Permanent", segmentCount = 4, currentValue = 0,
                  isVisibleToPlayers = true, isTemporary = false });
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Temp1", segmentCount = 4, currentValue = 0,
                  isVisibleToPlayers = true, isTemporary = true });
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Temp2", segmentCount = 6, currentValue = 0,
                  isVisibleToPlayers = false, isTemporary = true });

        var deleteResp = await gm.DeleteAsync($"/api/games/{gameId}/clocks/temporary");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Only the permanent clock remains
        var detail = await (await gm.GetAsync($"/api/games/{gameId}"))
            .Content.ReadFromJsonAsync<GameDetailDto>();
        detail!.Clocks.Should().HaveCount(1);
        detail.Clocks[0].Name.Should().Be("Permanent");
        detail.Clocks[0].IsTemporary.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteTemporary_AsPlayer_Returns403()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-del-temp-403-gm@test.com");

        var inviteResp = await gm.PostAsJsonAsync($"/api/games/{gameId}/invites", new { });
        var invite = await inviteResp.Content.ReadFromJsonAsync<PlayerInviteDto>();

        var player = await factory.CreateAuthenticatedClientAsync("clock-del-temp-403-p@test.com");
        await player.PostAsJsonAsync("/api/invites/consume", new { token = invite!.Token });

        var resp = await player.DeleteAsync($"/api/games/{gameId}/clocks/temporary");
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteTemporary_WhenNoneExist_Returns204()
    {
        var (gm, gameId) = await CreateGameAsGmAsync("clock-del-temp-empty@test.com");
        await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Perm", segmentCount = 4, currentValue = 0,
                  isVisibleToPlayers = true, isTemporary = false });

        var resp = await gm.DeleteAsync($"/api/games/{gameId}/clocks/temporary");
        resp.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var detail = await (await gm.GetAsync($"/api/games/{gameId}"))
            .Content.ReadFromJsonAsync<GameDetailDto>();
        detail!.Clocks.Should().HaveCount(1);
        detail.Clocks[0].Name.Should().Be("Perm");
    }
}
