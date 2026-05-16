// backend/HeistLog.Api/Controllers/ObserveController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Api.Controllers;

[ApiController]
[Route("api/games/{gameId:guid}/observe")]
public class ObserveController(
    AppDbContext db,
    IObserverLinkService observerLinkService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<GameDetailDto>> GetGameAsObserver(
        Guid gameId, [FromQuery] Guid? token)
    {
        if (token is null)
            return StatusCode(403);

        var isValid = await observerLinkService.ValidateObserverTokenAsync(token.Value, gameId);
        if (!isValid)
            return StatusCode(403);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId);
        if (game is null)
            return NotFound();

        var participants = await db.GameParticipants
            .Include(gp => gp.User)
            .Where(gp => gp.GameId == gameId)
            .Select(gp => new ParticipantDto(
                gp.UserId,
                gp.User.DisplayName ?? string.Empty,
                gp.Role.ToString()))
            .ToListAsync();

        var clocks = await db.Clocks
            .Where(c => c.GameId == gameId && c.IsVisibleToPlayers)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new ClockDto(
                c.Id, c.GameId, c.Name, c.SegmentCount, c.CurrentValue,
                c.IsVisibleToPlayers, c.CreatedAt))
            .ToListAsync();

        return Ok(new GameDetailDto(
            game.Id,
            game.Name,
            game.Description,
            game.CreatedAt,
            "Observer",
            participants,
            clocks));
    }
}
