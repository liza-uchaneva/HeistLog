using FluentAssertions;
using HeistLog.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;

namespace HeistLog.Tests.Auth;

public class AuthControllerTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public AuthControllerTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Me_WhenUnauthenticated_Returns401()
    {
        var response = await _client.GetAsync("/api/auth/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_WhenUnauthenticated_Returns204()
    {
        // Logout should succeed even without an active session
        var response = await _client.PostAsync("/api/auth/logout", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Login_WithGoogle_IssuesOAuthRedirect()
    {
        // Do not follow redirects — we want to confirm the challenge is issued
        var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await noRedirectClient.GetAsync("/api/auth/login/google");

        // Identity issues a 302 redirect to accounts.google.com
        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.Host.Should().Contain("accounts.google.com");
    }

    [Fact]
    public async Task Login_WithDiscord_IssuesOAuthRedirect()
    {
        var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await noRedirectClient.GetAsync("/api/auth/login/discord");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location?.Host.Should().Contain("discord.com");
    }

    [Fact]
    public async Task LinkProvider_WhenUnauthenticated_Returns401()
    {
        var noRedirectClient = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await noRedirectClient.GetAsync("/api/auth/link/google");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
