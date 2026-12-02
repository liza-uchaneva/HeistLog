using FluentAssertions;
using HeistLog.Infrastructure.Identity;
using HeistLog.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace HeistLog.Tests.Auth;

public class ExternalLoginResolverTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public ExternalLoginResolverTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static ExternalLoginInfo Info(
        string provider, string key, string? email, bool? emailVerified, string? name = "Someone")
    {
        var claims = new List<Claim>();
        if (email != null) claims.Add(new Claim(ClaimTypes.Email, email));
        if (name != null) claims.Add(new Claim(ClaimTypes.Name, name));
        if (emailVerified != null)
            claims.Add(new Claim(OAuthConfiguration.EmailVerifiedClaim, emailVerified.Value ? "True" : "False"));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, provider));
        return new ExternalLoginInfo(principal, provider, key, provider);
    }

    private static string UniqueEmail() => $"resolver-{Guid.NewGuid():N}@example.com";

    [Fact]
    public async Task NewEmail_CreatesUserAndLinksLogin()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<ExternalLoginResolver>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = UniqueEmail();

        var result = await resolver.FindOrCreateAsync(Info("Google", Guid.NewGuid().ToString(), email, true));

        result.Outcome.Should().Be(ExternalLoginOutcome.Created);
        result.User!.Email.Should().Be(email);
        var logins = await userManager.GetLoginsAsync(result.User);
        logins.Select(l => l.LoginProvider).Should().Equal("Google");
    }

    [Fact]
    public async Task ExistingEmailFromOtherProvider_WithVerifiedEmail_LinksToExistingUser()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<ExternalLoginResolver>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = UniqueEmail();

        var first = await resolver.FindOrCreateAsync(Info("Discord", Guid.NewGuid().ToString(), email, true));
        first.Outcome.Should().Be(ExternalLoginOutcome.Created);

        // Same email, different casing — Identity normalizes, so it is the same account
        var second = await resolver.FindOrCreateAsync(
            Info("Google", Guid.NewGuid().ToString(), email.ToUpperInvariant(), true));

        second.Outcome.Should().Be(ExternalLoginOutcome.Linked);
        second.User!.Id.Should().Be(first.User!.Id);
        var logins = await userManager.GetLoginsAsync(second.User);
        logins.Select(l => l.LoginProvider).Should().BeEquivalentTo(["Discord", "Google"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task ExistingEmail_WithUnverifiedEmail_DoesNotLink(bool? verified)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<ExternalLoginResolver>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = UniqueEmail();

        var first = await resolver.FindOrCreateAsync(Info("Google", Guid.NewGuid().ToString(), email, true));

        var second = await resolver.FindOrCreateAsync(Info("Discord", Guid.NewGuid().ToString(), email, verified));

        second.Outcome.Should().Be(ExternalLoginOutcome.AccountExists);
        second.User.Should().BeNull();
        var logins = await userManager.GetLoginsAsync(first.User!);
        logins.Select(l => l.LoginProvider).Should().Equal("Google");
    }

    [Fact]
    public async Task MissingEmail_ReturnsEmailRequired()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var resolver = scope.ServiceProvider.GetRequiredService<ExternalLoginResolver>();

        var result = await resolver.FindOrCreateAsync(Info("Discord", Guid.NewGuid().ToString(), null, null));

        result.Outcome.Should().Be(ExternalLoginOutcome.EmailRequired);
        result.User.Should().BeNull();
    }
}
