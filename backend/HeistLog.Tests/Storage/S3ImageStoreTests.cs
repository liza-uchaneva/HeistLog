using Amazon.S3.Model;
using FluentAssertions;
using HeistLog.Application.Interfaces;
using HeistLog.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Tests.Storage;

public class S3ImageStoreTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    private IImageStore Store => factory.Services.GetRequiredService<IImageStore>();

    private async Task<List<string>> KeysAsync(string prefix) =>
        (await factory.S3.ListObjectsV2Async(new ListObjectsV2Request { BucketName = TestWebApplicationFactory.Bucket, Prefix = prefix }))
            .S3Objects?.Select(o => o.Key).ToList() ?? [];

    [Fact]
    public async Task Save_ThenPublicUrlServesBytes()
    {
        var key = $"uploads/{Guid.NewGuid()}/a-1234abcd.jpg";
        await Store.SaveAsync(key, new MemoryStream([0xFF, 0xD8, 0xFF]), "image/jpeg");

        using var http = new HttpClient();
        var resp = await http.GetAsync(Store.PublicUrl(key));
        resp.IsSuccessStatusCode.Should().BeTrue();
        (await resp.Content.ReadAsByteArrayAsync()).Should().Equal(0xFF, 0xD8, 0xFF);
        resp.Content.Headers.ContentType!.MediaType.Should().Be("image/jpeg");
    }

    [Fact]
    public void PublicUrl_JoinsBaseAndKey()
    {
        Store.PublicUrl("uploads/x/y.png").Should().Be($"{factory.StorageBaseUrl.TrimEnd('/')}/uploads/x/y.png");
    }

    [Fact]
    public async Task Delete_RemovesObject()
    {
        var prefix = $"uploads/{Guid.NewGuid()}/";
        await Store.SaveAsync(prefix + "a.jpg", new MemoryStream([1]), "image/jpeg");
        await Store.DeleteAsync(prefix + "a.jpg");
        (await KeysAsync(prefix)).Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_MissingKey_NoThrow()
    {
        var act = () => Store.DeleteAsync($"uploads/{Guid.NewGuid()}/nope.jpg");
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeletePrefix_RemovesOnlyThatPrefix()
    {
        var a = $"uploads/{Guid.NewGuid()}/";
        var b = $"uploads/{Guid.NewGuid()}/";
        await Store.SaveAsync(a + "1-aaaaaaaa.jpg", new MemoryStream([1]), "image/jpeg");
        await Store.SaveAsync(a + "2-bbbbbbbb.jpg", new MemoryStream([2]), "image/jpeg");
        await Store.SaveAsync(b + "1-cccccccc.jpg", new MemoryStream([3]), "image/jpeg");

        await Store.DeletePrefixAsync(a);

        (await KeysAsync(a)).Should().BeEmpty();
        (await KeysAsync(b)).Should().ContainSingle();
    }
}
