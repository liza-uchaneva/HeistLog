// backend/HeistLog.Api/Controllers/GamesController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

public record CreateGameRequest(
    [Required, MaxLength(200)] string Name,
    [MaxLength(2000)] string? Description);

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

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GameDetailDto>> GetGame(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var game = await _gameService.GetGameAsync(userId, id);
        if (game == null) return NotFound();
        return Ok(game);
    }
}
