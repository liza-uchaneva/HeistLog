using AspNet.Security.OAuth.Discord;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HeistLog.Infrastructure.Identity;

public static class OAuthConfiguration
{
    /// <summary>Claim carrying the provider's "this email is verified" flag ("True"/"False").</summary>
    public const string EmailVerifiedClaim = "email_verified";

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
                // v3 userinfo returns "email_verified"
                options.ClaimActions.MapJsonKey(EmailVerifiedClaim, "email_verified");
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = securePolicy;
            })
            .AddDiscord(options =>
            {
                options.ClientId = configuration["OAuth:Discord:ClientId"]!;
                options.ClientSecret = configuration["OAuth:Discord:ClientSecret"]!;
                options.CallbackPath = "/api/auth/callback/discord";
                options.Scope.Add("email"); // Discord requires explicit email scope; identify is added by the provider by default
                // /users/@me returns "verified" for the account's email
                options.ClaimActions.MapJsonKey(EmailVerifiedClaim, "verified");
                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = securePolicy;
            });

        services.AddScoped<ExternalLoginResolver>();

        return services;
    }
}
