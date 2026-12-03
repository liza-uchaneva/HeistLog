using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Factions;

public class FactionsCrudTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    [Fact]
    public async Task Create_AsGm_201_AndListed()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var resp = await gm.PostAsJsonAsync(Url(gameId), new { name = "Bluecoats", description = (string?)null });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);

        var list = await gm.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId));
        list.Should().ContainSingle();
        list![0].Name.Should().Be("Bluecoats");
        list[0].CrewStatus.Should().Be(0);
        list[0].MemberCount.Should().Be(0);
    }

    [Fact]
    public async Task Create_AsPlayer_403()
    {
        var (_, player, gameId) = await SetupGameAsync(factory);
        var resp = await player.PostAsJsonAsync(Url(gameId), new { name = "X", description = (string?)null });
        resp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_EmptyName_400()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var resp = await gm.PostAsJsonAsync(Url(gameId), new { name = "  ", description = (string?)null });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_Detail_ReturnsNotesClocksEmptyRelations()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var dto = await GetAsync(gm, gameId, f.Id);
        dto.Name.Should().Be("Bluecoats");
        dto.Links.Should().BeEmpty();
        dto.Members.Should().BeEmpty();
        dto.Notes.Should().BeEmpty();
        dto.LinkedClocks.Should().BeEmpty();
        dto.SheetId.Should().BeNull();
    }

    [Fact]
    public async Task HiddenFaction_PlayerList_Excludes_GmList_Includes()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        await CreateAsync(gm, gameId, "Visible");
        await CreateAsync(gm, gameId, "Secret", hidden: true);

        (await gm.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId)))!.Should().HaveCount(2);
        var pl = await player.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId));
        pl!.Select(f => f.Name).Should().Equal("Visible");
    }

    [Fact]
    public async Task HiddenFaction_PlayerGet_404()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        (await player.GetAsync(Url(gameId, $"/{f.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await gm.GetAsync(Url(gameId, $"/{f.Id}"))).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task HiddenFaction_PlayerAddNote_404()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        var resp = await player.PostAsJsonAsync(Url(gameId, $"/{f.Id}/notes"), new { content = "hi", visibility = "Public" });
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task VisibleFaction_PlayerAddPublicNote_201_AndGmSeesIt()
    {
        var (gm, player, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var resp = await player.PostAsJsonAsync(Url(gameId, $"/{f.Id}/notes"), new { content = "they patrol at night", visibility = "Public" });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        (await GetAsync(gm, gameId, f.Id)).Notes.Select(n => n.Content).Should().Equal("they patrol at night");
    }

    [Fact]
    public async Task Update_AsGm_ChangesName()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var resp = await gm.PatchAsJsonAsync(Url(gameId, $"/{f.Id}"), new { name = "City Watch", description = "cops" });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await GetAsync(gm, gameId, f.Id);
        dto.Name.Should().Be("City Watch");
        dto.Description.Should().Be("cops");
    }

    [Fact]
    public async Task Delete_AsGm_204_ThenGet_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        (await gm.DeleteAsync(Url(gameId, $"/{f.Id}"))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await gm.GetAsync(Url(gameId, $"/{f.Id}"))).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadImage_SetsImageUrl()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var resp = await gm.PostAsync(Url(gameId, $"/{f.Id}/image"), Jpeg());
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        (await GetAsync(gm, gameId, f.Id)).ImageUrl.Should().MatchRegex(
            $"^{System.Text.RegularExpressions.Regex.Escape(factory.StorageBaseUrl)}/uploads/{gameId}/{f.Id}-[0-9a-f]{{8}}\\.jpg$");
    }

    [Fact]
    public async Task LinkClock_FromOtherGame_404()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (gm2, _, otherGame) = await SetupGameAsync(factory);
        var clock = await (await gm2.PostAsJsonAsync($"/api/games/{otherGame}/clocks",
                new { name = "C", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true, isTemporary = false }))
            .Content.ReadFromJsonAsync<ClockDto>();
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var resp = await gm.PostAsync(Url(gameId, $"/{f.Id}/clocks/{clock!.Id}"), null);
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Broadcast_VisibleCreate_SentToGmAndPlayers()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var since = factory.Hub.Sends.Count;
        await CreateAsync(gm, gameId, "Bluecoats");
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task Broadcast_HiddenFactionUpdate_GmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Secret", hidden: true);
        var since = factory.Hub.Sends.Count;
        await gm.PatchAsJsonAsync(Url(gameId, $"/{f.Id}"), new { name = "Still secret", description = (string?)null });
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }
}
