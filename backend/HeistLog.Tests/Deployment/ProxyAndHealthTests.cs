using System.Net;
using FluentAssertions;
using HeistLog.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace HeistLog.Tests.Deployment;

// Production runs behind DigitalOcean's HTTPS proxy, which forwards plain HTTP with X-Forwarded-Proto.
public class ProxyAndHealthTests(TestWebApplicationFactory factory) : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task Healthz_Anonymous_200()
    {
        var resp = await factory.CreateClient().GetAsync("/healthz");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GoogleLogin_BehindHttpsProxy_RedirectUriIsHttps()
    {
        var client = factory.WithWebHostBuilder(b =>
            {
                b.UseSetting("OAuth:Google:ClientId", "test-client-id");
                b.UseSetting("OAuth:Google:ClientSecret", "test-client-secret");
            })
            .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login/google");
        req.Headers.Add("X-Forwarded-Proto", "https");

        var resp = await client.SendAsync(req);

        resp.StatusCode.Should().Be(HttpStatusCode.Redirect);
        resp.Headers.Location!.ToString()
            .Should().Contain("redirect_uri=https%3A%2F%2Flocalhost%2Fapi%2Fauth%2Fcallback%2Fgoogle");
    }
}
