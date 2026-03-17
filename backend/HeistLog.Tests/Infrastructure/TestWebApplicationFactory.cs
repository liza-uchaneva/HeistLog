using HeistLog.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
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
        });

        // "Development" loads dotnet user-secrets (needed for OAuth keys in redirect tests)
        // and triggers db.Database.MigrateAsync() via the startup check in Program.cs
        builder.UseEnvironment("Development");
    }

    // IAsyncLifetime.DisposeAsync returns Task — use 'new' to intentionally hide
    // WebApplicationFactory<T>.DisposeAsync() (which returns ValueTask)
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();           // disposes the test host
        await _postgres.DisposeAsync();      // stops and removes the container
    }
}
