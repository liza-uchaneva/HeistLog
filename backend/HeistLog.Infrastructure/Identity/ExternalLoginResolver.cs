using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace HeistLog.Infrastructure.Identity;

public enum ExternalLoginOutcome
{
    /// <summary>A new account was created and the external login linked to it.</summary>
    Created,
    /// <summary>The external login was linked to an existing account with the same email.</summary>
    Linked,
    /// <summary>The provider supplied no email address.</summary>
    EmailRequired,
    /// <summary>An account with this email exists, but the provider did not confirm the
    /// email is verified, so it is not safe to link automatically.</summary>
    AccountExists,
    /// <summary>Identity rejected the create or link; see logs.</summary>
    Failed,
}

public sealed record ExternalLoginResolution(ExternalLoginOutcome Outcome, ApplicationUser? User = null);

/// <summary>
/// Resolves an external login that has no linked account yet: links it to an existing
/// account with the same (provider-verified) email, or creates a new account.
/// </summary>
public class ExternalLoginResolver
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ExternalLoginResolver> _logger;

    public ExternalLoginResolver(UserManager<ApplicationUser> userManager, ILogger<ExternalLoginResolver> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<ExternalLoginResolution> FindOrCreateAsync(ExternalLoginInfo info)
    {
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email))
            return new(ExternalLoginOutcome.EmailRequired);

        var existing = await _userManager.FindByEmailAsync(email);
        if (existing != null)
        {
            // Only trust the email to identify the account when the provider vouches for it;
            // otherwise anyone could claim an address and take over the account.
            if (!IsEmailVerified(info.Principal))
            {
                _logger.LogWarning(
                    "{Provider} login for an existing account's email was not linked: email not verified by provider",
                    info.LoginProvider);
                return new(ExternalLoginOutcome.AccountExists);
            }

            var linkResult = await _userManager.AddLoginAsync(existing, info);
            if (!linkResult.Succeeded)
            {
                LogErrors("link", info.LoginProvider, linkResult);
                return new(ExternalLoginOutcome.Failed);
            }

            _logger.LogInformation("Linked {Provider} login to existing user {UserId}", info.LoginProvider, existing.Id);
            return new(ExternalLoginOutcome.Linked, existing);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = info.Principal.Identity?.Name ?? email,
        };

        var createResult = await _userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            LogErrors("create", info.LoginProvider, createResult);
            return new(ExternalLoginOutcome.Failed);
        }

        var addLoginResult = await _userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
        {
            LogErrors("link", info.LoginProvider, addLoginResult);
            await _userManager.DeleteAsync(user); // clean up orphaned user
            return new(ExternalLoginOutcome.Failed);
        }

        return new(ExternalLoginOutcome.Created, user);
    }

    private static bool IsEmailVerified(ClaimsPrincipal principal) =>
        string.Equals(
            principal.FindFirstValue(OAuthConfiguration.EmailVerifiedClaim),
            "true",
            StringComparison.OrdinalIgnoreCase);

    private void LogErrors(string action, string provider, IdentityResult result) =>
        _logger.LogError(
            "Failed to {Action} user for {Provider} login: {Errors}",
            action, provider,
            string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}")));
}
