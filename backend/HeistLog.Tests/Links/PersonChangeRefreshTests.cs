using System.Net.Http.Json;
using FluentAssertions;
using HeistLog.Tests.Infrastructure;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Links;

// A person's name, picture and existence show up on the map and in other cards' link lists, so
// changing them must make clients refetch those (FactionsChanged), not only patch the person.
public class PersonChangeRefreshTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    [Fact]
    public async Task DeletePerson_SendsFactionsChanged()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var since = factory.Hub.Sends.Count;
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}")).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task DeleteHiddenPerson_FactionsChangedToGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook", hidden: true);
        var since = factory.Hub.Sends.Count;
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}")).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }

    [Fact]
    public async Task RenamePerson_SendsFactionsChanged()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task PersonImageUploadAndDelete_SendFactionsChanged()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var since = factory.Hub.Sends.Count;
        (await gm.PostAsync($"/api/games/{gameId}/people/{rook}/image", Jpeg())).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
        since = factory.Hub.Sends.Count;
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}/image")).EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeTrue();
    }

    [Fact]
    public async Task RenameHiddenPerson_FactionsChangedToGmOnly()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook", hidden: true);
        var since = factory.Hub.Sends.Count;
        (await gm.PatchAsJsonAsync($"/api/games/{gameId}/people/{rook}", new { name = "Rook II", description = (string?)null }))
            .EnsureSuccessStatusCode();
        Sent(factory.Hub, since, gameId, "gm", "FactionsChanged").Should().BeTrue();
        Sent(factory.Hub, since, gameId, "players", "FactionsChanged").Should().BeFalse();
    }
}
