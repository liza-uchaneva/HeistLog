// backend/HeistLog.Api/Controllers/InvitesController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

public record GenerateInviteRequest([Range(1, 8760)] int? ExpiryHours);
public record ConsumeInviteRequest(Guid Token);

[ApiController]
[Route("api/games/{gameId:guid}/invites")]
[Authorize]
public class InvitesController : ControllerBase
{
    private readonly IInviteService _inviteService;

    public InvitesController(IInviteService inviteService)
    {
        _inviteService = inviteService;
    }

    /// <summary>GM generates a single-use invite token for their game.</summary>
    [HttpPost]
    public async Task<ActionResult<PlayerInviteDto>> GenerateInvite(
        Guid gameId, [FromBody] GenerateInviteRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var invite = await _inviteService.GenerateInviteAsync(
                userId, gameId,
                request.ExpiryHours.HasValue ? TimeSpan.FromHours(request.ExpiryHours.Value) : null);
            return Ok(invite);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Consumes an invite token, joining the current user to the game as a Player.
    /// Note: absolute path — no gameId in URL; game is determined by token.
    /// </summary>
    [HttpPost("/api/invites/consume")]
    public async Task<ActionResult<GameDto>> ConsumeInvite([FromBody] ConsumeInviteRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        try
        {
            var game = await _inviteService.ConsumeInviteAsync(userId, request.Token);
            return Ok(game);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = "invite_not_found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
