using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace HeistLog.Tests.Infrastructure;

public class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithDatabase("heistlog_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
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
    }
}
