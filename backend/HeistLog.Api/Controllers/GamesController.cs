// backend/HeistLog.Api/Controllers/GamesController.cs
using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

public record CreateGameRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(2000)] string? Description);

public record UpdateGameRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(2000)] string? Description);

[ApiController]
[Route("api/games")]
[Authorize]
public class GamesController(IGameService gameService, IHubContext<GameHub> hub) : ControllerBase
{
    private static string GmGroup(Guid gameId) => $"game:{gameId}:gm";
    private static string PlayersGroup(Guid gameId) => $"game:{gameId}:players";
    private static string ObserversGroup(Guid gameId) => $"game:{gameId}:observers";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    public async Task<ActionResult<GameDto>> CreateGame([FromBody] CreateGameRequest request)
    {
        var game = await gameService.CreateGameAsync(UserId, request.Name, request.Description);
        return CreatedAtAction(nameof(GetGames), game);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GameDto>>> GetGames()
    {
        var games = await gameService.GetGamesForUserAsync(UserId);
        return Ok(games);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GameDetailDto>> GetGame(Guid id)
    {
        var game = await gameService.GetGameAsync(UserId, id);
        if (game == null) return NotFound();
        return Ok(game);
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<GameDetailDto>> UpdateGame(Guid id, [FromBody] UpdateGameRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        try
        {
            var updated = await gameService.UpdateGameAsync(UserId, id, request.Name.Trim(), request.Description?.Trim());
            return Ok(updated);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteGame(Guid id)
    {
        try
        {
            await gameService.DeleteGameAsync(UserId, id);
            await hub.Clients.Group(GmGroup(id)).SendAsync("GameDeleted");
            await hub.Clients.Group(PlayersGroup(id)).SendAsync("GameDeleted");
            await hub.Clients.Group(ObserversGroup(id)).SendAsync("GameDeleted");
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    // IMPORTANT: this route must appear before participants/{targetUserId} so the
    // literal segment "me" wins over the {targetUserId} parameter in routing.
    [HttpDelete("{id:guid}/participants/me")]
    public async Task<IActionResult> LeaveGame(Guid id)
    {
        try
        {
            await gameService.LeaveGameAsync(UserId, id);
            await hub.Clients.Group(GmGroup(id)).SendAsync("PlayerRemoved", UserId);
            await hub.Clients.Group(PlayersGroup(id)).SendAsync("PlayerRemoved", UserId);
            await hub.Clients.Group(ObserversGroup(id)).SendAsync("PlayerRemoved", UserId);
            return NoContent();
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}/participants/{targetUserId}")]
    public async Task<IActionResult> RemoveParticipant(Guid id, string targetUserId)
    {
        try
        {
            await gameService.RemoveParticipantAsync(UserId, id, targetUserId);
            await hub.Clients.Group(GmGroup(id)).SendAsync("PlayerRemoved", targetUserId);
            await hub.Clients.Group(PlayersGroup(id)).SendAsync("PlayerRemoved", targetUserId);
            await hub.Clients.Group(ObserversGroup(id)).SendAsync("PlayerRemoved", targetUserId);
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
