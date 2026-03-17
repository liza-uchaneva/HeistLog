// backend/HeistLog.Api/Controllers/ObserverLinksController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

[ApiController]
[Route("api/games/{gameId}/observer-link")]
public class ObserverLinksController : ControllerBase
{
    private readonly IObserverLinkService _observerLinkService;

    public ObserverLinksController(IObserverLinkService observerLinkService)
    {
        _observerLinkService = observerLinkService;
    }

    /// <summary>
    /// GM generates a new observer link, revoking any previously active link.
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<ObserverLinkDto>> GenerateObserverLink(Guid gameId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var link = await _observerLinkService.GenerateObserverLinkAsync(userId, gameId);
            return Ok(link);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// GM revokes all active observer links for the game.
    /// </summary>
    [Authorize]
    [HttpDelete]
    public async Task<IActionResult> RevokeObserverLink(Guid gameId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            await _observerLinkService.RevokeObserverLinkAsync(userId, gameId);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Validates an observer token. No authentication required — called by observers.
    /// Returns 200 if valid, 403 if invalid or revoked.
    /// </summary>
    [HttpGet("validate")]
    public async Task<IActionResult> ValidateObserverLink(Guid gameId, [FromQuery] Guid token)
    {
        var isValid = await _observerLinkService.ValidateObserverTokenAsync(token, gameId);
        // Use StatusCode(403) rather than Forbid() — Forbid() can trigger an auth challenge
        // redirect for anonymous callers, while StatusCode returns a flat 403 in all cases.
        return isValid ? Ok() : StatusCode(403);
    }
}
