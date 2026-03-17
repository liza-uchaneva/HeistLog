// backend/HeistLog.Api/Controllers/GamesController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

[ApiController]
[Route("api/games")]
[Authorize]
public class GamesController : ControllerBase
{
    private readonly IGameService _gameService;

    public GamesController(IGameService gameService)
    {
        _gameService = gameService;
    }

    [HttpPost]
    public async Task<ActionResult<GameDto>> CreateGame([FromBody] CreateGameRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var game = await _gameService.CreateGameAsync(userId, request.Name, request.Description);
        return CreatedAtAction(nameof(GetGames), game);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GameDto>>> GetGames()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var games = await _gameService.GetGamesForUserAsync(userId);
        return Ok(games);
    }
}

// Request model — not shared; kept local to this controller
public record CreateGameRequest(string Name, string? Description);
