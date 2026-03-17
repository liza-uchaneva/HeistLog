using HeistLog.Application.DTOs;
using HeistLog.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    /// <summary>
    /// Initiates OAuth challenge. Redirects the browser to the provider login page.
    /// provider: "google" or "discord"
    /// </summary>
    [HttpGet("login/{provider}")]
    public IActionResult Login(string provider, [FromQuery] string? returnUrl = null)
    {
        var callbackUrl = Url.Action(nameof(ExternalLoginCallback), new { returnUrl });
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
            return Redirect("http://localhost:5173/login?error=oauth_failed");

        // Existing user with this provider already linked — sign in
        var result = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: true);

        if (result.Succeeded)
            return Redirect(returnUrl ?? "http://localhost:5173/dashboard");

        // New user — create account and link provider
        var email = info.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var displayName = info.Principal.Identity?.Name ?? email;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
        };

        var createResult = await _userManager.CreateAsync(user);
        if (!createResult.Succeeded)
            return Redirect("http://localhost:5173/login?error=user_creation_failed");

        await _userManager.AddLoginAsync(user, info);
        await _signInManager.SignInAsync(user, isPersistent: true);

        return Redirect(returnUrl ?? "http://localhost:5173/dashboard");
    }

    /// <summary>
    /// Returns the currently authenticated user. Returns 401 if not logged in.
    /// </summary>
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
    [HttpGet("link/{provider}")]
    public IActionResult LinkProvider(string provider)
    {
        if (User.Identity?.IsAuthenticated != true) return Unauthorized();

        var callbackUrl = Url.Action(nameof(LinkProviderCallback));
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(
            provider, callbackUrl);
        return Challenge(properties, provider);
    }

    /// <summary>
    /// Callback after linking flow. Adds the new UserLogin row to the existing account.
    /// </summary>
    [HttpGet("link/callback")]
    public async Task<IActionResult> LinkProviderCallback()
    {
        if (User.Identity?.IsAuthenticated != true) return Unauthorized();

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

        return Redirect("http://localhost:5173/settings?linked=true");
    }
}
