using FluentAssertions;
using HeistLog.Infrastructure.Data;
using HeistLog.Tests.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Tests.Deployment;

// Sign-in cookies are encrypted with data-protection keys. Keeping the keys in Postgres means a
// redeploy (new container) doesn't log everyone out.
public class DataProtectionTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task DataProtection_KeysPersistedInDatabase()
    {
        factory.Services.GetRequiredService<IDataProtectionProvider>().CreateProtector("test").Protect("x");

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Set<DataProtectionKey>().CountAsync()).Should().BeGreaterThan(0);
    }
}
