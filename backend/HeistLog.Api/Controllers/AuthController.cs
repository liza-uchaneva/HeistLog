using HeistLog.Application.DTOs;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Google;

namespace HeistLog.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly string _frontendBaseUrl;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _frontendBaseUrl = configuration["Frontend:BaseUrl"] ?? "http://localhost:5173";
    }

    /// <summary>
    /// Initiates OAuth challenge. Redirects the browser to the provider login page.
    /// provider: "google" or "discord"
    /// </summary>
    [HttpGet("login/google")]
    public IActionResult GoogleLogin([FromQuery] string? returnUrl = null)
    {
        var callbackUrl = Url.Action(nameof(ExternalLoginCallback), new { returnUrl });
        var provider = GoogleDefaults.AuthenticationScheme;

        var properties = _signInManager.ConfigureExternalAuthenticationProperties(
            provider, callbackUrl);

        return Challenge(properties, provider);
    }

    [HttpGet("login/discord")]
    public IActionResult DiscordLogin([FromQuery] string? returnUrl = null)
    {
        var callbackUrl = Url.Action(nameof(ExternalLoginCallback), new { returnUrl });
        var provider = "Discord";

        var properties = _signInManager.ConfigureExternalAuthenticationProperties(
            provider, callbackUrl);

        return Challenge(properties, provider);
    }

    /// <summary>
    /// OAuth callback. Called by Identity middleware after the provider redirects back.
    /// Signs in existing users or creates a new account for first-time users.
    /// </summary>
    [HttpGet("callback")]
    public async Task<IActionResult> ExternalLoginCallback([FromQuery] string? returnUrl = null)
    {
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
            return Redirect($"{_frontendBaseUrl}/login?error=oauth_failed");

        // Existing user with this provider already linked — sign in
        var result = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: true);

        if (result.Succeeded)
            return Redirect(SafeReturnUrl(returnUrl));

        if (result.IsLockedOut)
            return Redirect($"{_frontendBaseUrl}/login?error=account_locked");

        if (result.IsNotAllowed)
            return Redirect($"{_frontendBaseUrl}/login?error=account_not_allowed");

        // Not found — new user, create account below
        var email = info.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        if (string.IsNullOrEmpty(email))
            return Redirect($"{_frontendBaseUrl}/login?error=email_required");

        var displayName = info.Principal.Identity?.Name ?? email;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
        };

        var createResult = await _userManager.CreateAsync(user);
        if (!createResult.Succeeded)
            return Redirect($"{_frontendBaseUrl}/login?error=user_creation_failed");

        var addLoginResult = await _userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
        {
            await _userManager.DeleteAsync(user); // clean up orphaned user
            return Redirect($"{_frontendBaseUrl}/login?error=user_creation_failed");
        }

        await _signInManager.SignInAsync(user, isPersistent: true);
        return Redirect(SafeReturnUrl(returnUrl));
    }

    /// <summary>
    /// Returns the currently authenticated user. Returns 401 if not logged in.
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var logins = await _userManager.GetLoginsAsync(user);
        var providers = logins.Select(l => l.LoginProvider).ToList();

        return Ok(new UserDto(user.Id, user.DisplayName, user.Email ?? string.Empty, providers));
    }

    /// <summary>
    /// Signs out the current user and clears the session cookie.
    /// </summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>
    /// Initiates linking a second OAuth provider to the currently logged-in account.
    /// User must already be authenticated.
    /// </summary>
    [Authorize]
    [HttpGet("link/{provider}")]
    public IActionResult LinkProvider(string provider)
    {
        string[] allowed = ["Google", "Discord"];
        if (!allowed.Contains(provider, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { error = "unsupported_provider" });

        var callbackUrl = Url.Action(nameof(LinkProviderCallback));
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(
            provider, callbackUrl);
        return Challenge(properties, provider);
    }

    /// <summary>
    /// Callback after linking flow. Adds the new UserLogin row to the existing account.
    /// </summary>
    [Authorize]
    [HttpGet("link/callback")]
    public async Task<IActionResult> LinkProviderCallback()
    {
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
            return BadRequest(new { error = "oauth_failed" });

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Unauthorized();

        // Check: is this provider already linked to a different account?
        var existingOwner = await _userManager.FindByLoginAsync(
            info.LoginProvider, info.ProviderKey);

        if (existingOwner != null && existingOwner.Id != currentUser.Id)
            return Conflict(new { error = "provider_linked_to_different_account" });

        // Check: already linked to this account?
        if (existingOwner?.Id == currentUser.Id)
            return BadRequest(new { error = "provider_already_linked" });

        var result = await _userManager.AddLoginAsync(currentUser, info);
        if (!result.Succeeded)
            return StatusCode(500, new { error = "link_failed" });

        return Redirect($"{_frontendBaseUrl}/settings?linked=true");
    }

    private string SafeReturnUrl(string? returnUrl)
    {
        // Only allow redirects to the known frontend origin
        if (!string.IsNullOrEmpty(returnUrl) &&
            returnUrl.StartsWith(_frontendBaseUrl + "/", StringComparison.OrdinalIgnoreCase))
        {
            return returnUrl;
        }
        return $"{_frontendBaseUrl}/dashboard";
    }
}
