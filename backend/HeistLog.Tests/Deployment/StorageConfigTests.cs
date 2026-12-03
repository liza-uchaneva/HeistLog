using FluentAssertions;
using HeistLog.Tests.Infrastructure;

namespace HeistLog.Tests.Deployment;

// A deploy with missing picture-storage settings must refuse to start, instead of passing the
// health check and then failing every games/people/factions request.
public class StorageConfigTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Theory]
    [InlineData("Storage:S3:ServiceUrl")]
    [InlineData("Storage:S3:Bucket")]
    [InlineData("Storage:S3:AccessKey")]
    [InlineData("Storage:S3:SecretKey")]
    [InlineData("Storage:S3:PublicBaseUrl")]
    public void MissingStorageSetting_AppFailsToStart(string key)
    {
        var broken = factory.WithWebHostBuilder(b => b.UseSetting(key, ""));
        var start = () => broken.CreateClient();
        start.Should().Throw<Exception>()
            .Which.ToString().Should().Contain(key.Split(':').Last());
    }
}
