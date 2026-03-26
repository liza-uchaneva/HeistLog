using AspNet.Security.OAuth.Discord;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HeistLog.Infrastructure.Identity;

public static class OAuthConfiguration
{
    public static IServiceCollection AddOAuthProviders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAuthentication()
            .AddGoogle(options =>
            {
                options.ClientId = configuration["OAuth:Google:ClientId"]!;
                options.ClientSecret = configuration["OAuth:Google:ClientSecret"]!;
                options.CallbackPath = "/api/auth/callback/google";
                options.SignInScheme = IdentityConstants.ExternalScheme;
            })
            .AddDiscord(options =>
            {
                options.ClientId = configuration["OAuth:Discord:ClientId"]!;
                options.ClientSecret = configuration["OAuth:Discord:ClientSecret"]!;
                options.CallbackPath = "/api/auth/callback/discord";
                options.Scope.Add("email"); // Discord requires explicit email scope; identify is added by the provider by default
            });

        return services;
    }
}
