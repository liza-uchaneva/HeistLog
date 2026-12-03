using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Amazon.S3;
using Amazon.S3.Model;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Testcontainers.PostgreSql;

namespace HeistLog.Tests.Infrastructure;

public class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithDatabase("heistlog_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    // Pictures go to S3-compatible storage; tests use a throwaway MinIO with a public-read bucket.
    // (MinIO no longer publishes images to Docker Hub; bitnamilegacy/minio is the same server, frozen.)
    // One MinIO serves the whole test run (~200 MB each; one per fixture exhausted Docker's memory and
    // got containers killed mid-test). Each factory gets its own bucket, so fixtures stay isolated.
    // Ryuk removes the container when the test run ends.
    private const string MinioUser = "heistlog";
    private const string MinioPassword = "heistlog_test_secret";
    private static readonly Lazy<Task<IContainer>> SharedMinio = new(async () =>
    {
        var container = new ContainerBuilder()
            .WithImage("bitnamilegacy/minio:2025.5.24")
            .WithEnvironment("MINIO_ROOT_USER", MinioUser)
            .WithEnvironment("MINIO_ROOT_PASSWORD", MinioPassword)
            .WithPortBinding(9000, true)
            // The Bitnami entrypoint starts MinIO in the background for setup, stops it, then starts it
            // for real; only the real start prints "API: http". Waiting for the health check alone can
            // pass during the temporary start, and requests in the restart gap get connection resets.
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilMessageIsLogged("API: http")
                .UntilHttpRequestIsSucceeded(r => r.ForPort(9000).ForPath("/minio/health/live")))
            .Build();
        await container.StartAsync();
        return container;
    });
    private IContainer _minio = null!;
    public string Bucket { get; } = $"test-{Guid.NewGuid():N}"[..30];
    public IAmazonS3 S3 { get; private set; } = null!;
    private string MinioEndpoint => $"http://{_minio.Hostname}:{_minio.GetMappedPublicPort(9000)}";
    public string StorageBaseUrl => $"{MinioEndpoint}/{Bucket}";

    public async Task InitializeAsync()
    {
        var minio = SharedMinio.Value;
        await Task.WhenAll(_postgres.StartAsync(), minio);
        _minio = await minio;
        S3 = new AmazonS3Client(MinioUser, MinioPassword, new AmazonS3Config
        {
            ServiceURL = MinioEndpoint,
            ForcePathStyle = true,
            AuthenticationRegion = "us-east-1",
        });
        await S3.PutBucketAsync(new PutBucketRequest { BucketName = Bucket });
        var policy = "{\"Version\":\"2012-10-17\",\"Statement\":[{\"Effect\":\"Allow\",\"Principal\":{\"AWS\":[\"*\"]},"
            + "\"Action\":[\"s3:GetObject\"],\"Resource\":[\"arn:aws:s3:::" + Bucket + "/*\"]}]}";
        await S3.PutBucketPolicyAsync(new PutBucketPolicyRequest { BucketName = Bucket, Policy = policy });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace real DB connection with test container connection string
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Override default auth scheme with test handler.
            // PostConfigure runs after AddIdentity's Configure, so this wins.
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
            });

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { });
        });

        // "Development" loads dotnet user-secrets (needed for OAuth keys in redirect tests)
        // and triggers db.Database.MigrateAsync() via the startup check in Program.cs
        builder.UseEnvironment("Development");

        builder.UseSetting("Storage:S3:ServiceUrl", MinioEndpoint);
        builder.UseSetting("Storage:S3:Bucket", Bucket);
        builder.UseSetting("Storage:S3:AccessKey", MinioUser);
        builder.UseSetting("Storage:S3:SecretKey", MinioPassword);
        builder.UseSetting("Storage:S3:PublicBaseUrl", StorageBaseUrl);
        builder.UseSetting("Storage:S3:Region", "us-east-1");
    }

    /// <summary>
    /// Creates an HttpClient authenticated as the given user.
    /// Creates the user in the test DB if they don't already exist.
    /// Each call with the same email returns a client for the same user ID.
    /// </summary>
    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string email = "test@example.com",
        string displayName = "Test User")
    {
        await using var scope = Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName,
            };
            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Failed to create test user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-UserId", user.Id);
        client.DefaultRequestHeaders.Add("X-Test-UserEmail", email);
        return client;
    }

    // IAsyncLifetime.DisposeAsync returns Task — use 'new' to intentionally hide
    // WebApplicationFactory<T>.DisposeAsync() (which returns ValueTask)
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();           // disposes the test host
        await _postgres.DisposeAsync();      // stops and removes the container
        S3?.Dispose();
    }
}
