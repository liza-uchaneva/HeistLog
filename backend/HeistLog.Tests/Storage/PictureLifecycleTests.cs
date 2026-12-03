using System.Net;
using System.Net.Http.Json;
using Amazon.S3;
using Amazon.S3.Model;
using FluentAssertions;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Tests.Infrastructure;
using HeistLog.Tests.Links;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static HeistLog.Tests.Factions.FactionTestKit;

namespace HeistLog.Tests.Storage;

// Pictures live in object storage: URLs point at the store, replacing/removing/deleting cleans up,
// and deleting a game removes everything it owned, pictures included.
public class PictureLifecycleTests(RecordingHubFactory factory) : IClassFixture<RecordingHubFactory>
{
    private string Base => factory.StorageBaseUrl.TrimEnd('/') + "/";

    private string KeyOf(string url)
    {
        url.Should().StartWith(Base);
        return url[Base.Length..];
    }

    private async Task<bool> ObjectExists(string key)
    {
        try
        {
            await factory.S3.GetObjectMetadataAsync(TestWebApplicationFactory.Bucket, key);
            return true;
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound) { return false; }
    }

    private async Task<int> CountUnder(string prefix) =>
        (await factory.S3.ListObjectsV2Async(new ListObjectsV2Request { BucketName = TestWebApplicationFactory.Bucket, Prefix = prefix }))
            .S3Objects?.Count ?? 0;

    private static async Task<PersonDto> UploadPersonPic(HttpClient gm, Guid gameId, Guid personId)
    {
        var resp = await gm.PostAsync($"/api/games/{gameId}/people/{personId}/image", Jpeg());
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<PersonDto>())!;
    }

    private static async Task<(Guid Id, string Url)> PlaceWithPic(HttpClient gm, Guid gameId)
    {
        var place = (await (await gm.PostAsJsonAsync($"/api/games/{gameId}/places", new { name = "Docks", description = (string?)null }))
            .Content.ReadFromJsonAsync<PlaceDto>())!;
        var resp = await gm.PostAsync($"/api/games/{gameId}/places/{place.Id}/image", Jpeg());
        resp.EnsureSuccessStatusCode();
        return (place.Id, (await resp.Content.ReadFromJsonAsync<PlaceDto>())!.ImageUrl!);
    }

    private static async Task<string> FactionPic(HttpClient gm, Guid gameId, Guid factionId)
    {
        var resp = await gm.PostAsync(Url(gameId, $"/{factionId}/image"), Jpeg());
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<FactionDto>())!.ImageUrl!;
    }

    [Fact]
    public async Task UploadPicture_StoresObjectAndUrlUsesStore()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var dto = await UploadPersonPic(gm, gameId, rook);

        dto.ImageUrl.Should().StartWith($"{Base}uploads/{gameId}/{rook}-");
        var key = KeyOf(dto.ImageUrl!);
        (await ObjectExists(key)).Should().BeTrue();
        (await factory.S3.GetObjectMetadataAsync(TestWebApplicationFactory.Bucket, key)).Headers.ContentType
            .Should().Be("image/jpeg");
    }

    [Fact]
    public async Task ReplacePicture_NewKeyAndOldObjectDeleted()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var first = KeyOf((await UploadPersonPic(gm, gameId, rook)).ImageUrl!);
        var second = KeyOf((await UploadPersonPic(gm, gameId, rook)).ImageUrl!);

        second.Should().NotBe(first);
        (await ObjectExists(first)).Should().BeFalse();
        (await ObjectExists(second)).Should().BeTrue();
    }

    [Fact]
    public async Task RemovePicture_DeletesObject()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var key = KeyOf((await UploadPersonPic(gm, gameId, rook)).ImageUrl!);
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}/image")).EnsureSuccessStatusCode();
        (await ObjectExists(key)).Should().BeFalse();
    }

    [Fact]
    public async Task DeletePerson_DeletesObject()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        var key = KeyOf((await UploadPersonPic(gm, gameId, rook)).ImageUrl!);
        (await gm.DeleteAsync($"/api/games/{gameId}/people/{rook}")).EnsureSuccessStatusCode();
        (await ObjectExists(key)).Should().BeFalse();
    }

    [Fact]
    public async Task DeletePlace_DeletesObject()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var (placeId, url) = await PlaceWithPic(gm, gameId);
        (await gm.DeleteAsync($"/api/games/{gameId}/places/{placeId}")).EnsureSuccessStatusCode();
        (await ObjectExists(KeyOf(url))).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFaction_DeletesObject()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        var url = await FactionPic(gm, gameId, f.Id);
        (await gm.DeleteAsync(Url(gameId, $"/{f.Id}"))).EnsureSuccessStatusCode();
        (await ObjectExists(KeyOf(url))).Should().BeFalse();
    }

    [Fact]
    public async Task PictureUrls_EverywhereUseStoreBaseUrl()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        await FactionPic(gm, gameId, f.Id);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await UploadPersonPic(gm, gameId, rook);
        (await gm.PostAsync(Url(gameId, $"/{f.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();
        await EntityLinkTests.CreateLinkIdAsync(gm, gameId, rook, f.Id);

        var faction = await GetAsync(gm, gameId, f.Id);
        faction.ImageUrl.Should().StartWith(Base);
        faction.Members.Single().ImageUrl.Should().StartWith(Base);
        (await gm.GetFromJsonAsync<List<FactionSummaryDto>>(Url(gameId)))!.Single().ImageUrl.Should().StartWith(Base);
        var graph = (await gm.GetFromJsonAsync<FactionGraphDto>(Url(gameId, "/graph")))!;
        var node = graph.Nodes.Single(n => n.Id == rook.ToString());
        node.ImageUrl.Should().StartWith(Base);
        node.Badges.Single().ImageUrl.Should().StartWith(Base);
        graph.Nodes.Single(n => n.Id == f.Id.ToString()).ImageUrl.Should().StartWith(Base);
        var person = (await gm.GetFromJsonAsync<List<PersonDto>>($"/api/games/{gameId}/people"))!.Single();
        person.Factions.Single().ImageUrl.Should().StartWith(Base);
    }

    [Fact]
    public async Task DeleteGame_RemovesAllRowsAndPictures()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var rook = await CreatePersonAsync(gm, gameId, "Rook");
        await UploadPersonPic(gm, gameId, rook);
        var (placeId, _) = await PlaceWithPic(gm, gameId);
        var f = await CreateAsync(gm, gameId, "Bluecoats");
        await FactionPic(gm, gameId, f.Id);
        (await gm.PostAsJsonAsync($"/api/games/{gameId}/people/{rook}/notes", new { content = "n", visibility = "Public" }))
            .EnsureSuccessStatusCode();
        (await gm.PostAsJsonAsync($"/api/games/{gameId}/clocks",
            new { name = "Heat", segmentCount = 4, currentValue = 0, isVisibleToPlayers = true, isTemporary = false }))
            .EnsureSuccessStatusCode();
        (await gm.PostAsync(Url(gameId, $"/{f.Id}/members/{rook}"), null)).EnsureSuccessStatusCode();
        await EntityLinkTests.CreateLinkIdAsync(gm, gameId, rook, f.Id);
        (await CountUnder($"uploads/{gameId}/")).Should().Be(3);
        var entityIds = new[] { rook, placeId, f.Id };

        (await gm.DeleteAsync($"/api/games/{gameId}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.GameEntities.CountAsync(e => e.GameId == gameId)).Should().Be(0);
        (await db.Clocks.CountAsync(c => c.GameId == gameId)).Should().Be(0);
        (await db.EntityLinks.CountAsync(l => l.GameId == gameId)).Should().Be(0);
        (await db.FactionMembers.CountAsync(m => m.FactionId == f.Id)).Should().Be(0);
        (await db.EntityNotes.CountAsync(n => entityIds.Contains(n.EntityId))).Should().Be(0);
        (await db.SheetInstances.CountAsync(i => i.GameId == gameId)).Should().Be(0);
        (await db.GameParticipants.CountAsync(p => p.GameId == gameId)).Should().Be(0);
        (await db.PlayerInvites.CountAsync(i => i.GameId == gameId)).Should().Be(0);
        (await CountUnder($"uploads/{gameId}/")).Should().Be(0);
    }

    // Wraps the real store but fails to delete a prefix, like an unreachable bucket.
    private sealed class FailingPrefixStore(IImageStore inner) : IImageStore
    {
        public Task SaveAsync(string key, Stream content, string contentType, CancellationToken ct = default) =>
            inner.SaveAsync(key, content, contentType, ct);
        public Task DeleteAsync(string key, CancellationToken ct = default) => inner.DeleteAsync(key, ct);
        public Task DeletePrefixAsync(string prefix, CancellationToken ct = default) =>
            throw new AmazonS3Exception("storage unreachable");
        public string PublicUrl(string key) => inner.PublicUrl(key);
    }

    [Fact]
    public async Task DeleteGame_StorageFails_StillDeletes()
    {
        var (gm, _, gameId) = await SetupGameAsync(factory);
        var failing = factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            var real = services.Single(d => d.ServiceType == typeof(IImageStore));
            services.Remove(real);
            services.AddSingleton<IImageStore>(sp =>
                new FailingPrefixStore((IImageStore)ActivatorUtilities.CreateInstance(sp, real.ImplementationType!)));
        }));
        var client = failing.CreateClient();
        foreach (var h in gm.DefaultRequestHeaders) client.DefaultRequestHeaders.Add(h.Key, h.Value);

        (await client.DeleteAsync($"/api/games/{gameId}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await gm.GetAsync($"/api/games/{gameId}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
