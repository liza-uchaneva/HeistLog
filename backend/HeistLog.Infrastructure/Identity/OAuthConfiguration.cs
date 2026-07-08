using AspNet.Security.OAuth.Discord;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HeistLog.Infrastructure.Identity;

public static class OAuthConfiguration
{
    public static IServiceCollection AddOAuthProviders(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment env)
    {
        var securePolicy = env.IsDevelopment()
            ? CookieSecurePolicy.None
            : CookieSecurePolicy.Always;

        services.AddAuthentication()
            .AddGoogle(options =>
            {
                options.ClientId = configuration["OAuth:Google:ClientId"]!;
                options.ClientSecret = configuration["OAuth:Google:ClientSecret"]!;
                options.CallbackPath = "/api/auth/callback/google";
                options.SignInScheme = IdentityConstants.ExternalScheme;
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = securePolicy;
            })
            .AddDiscord(options =>
            {
                options.ClientId = configuration["OAuth:Discord:ClientId"]!;
                options.ClientSecret = configuration["OAuth:Discord:ClientSecret"]!;
                options.CallbackPath = "/api/auth/callback/discord";
                options.Scope.Add("email"); // Discord requires explicit email scope; identify is added by the provider by default
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = securePolicy;
            });

        return services;
    }
}
