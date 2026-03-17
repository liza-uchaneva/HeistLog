// backend/HeistLog.Infrastructure/Services/GameService.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class GameService : IGameService
{
    private readonly AppDbContext _db;

    public GameService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<GameDto> CreateGameAsync(string userId, string name, string? description)
    {
        var game = new Game
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedById = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        _db.Games.Add(game);

        var participant = new GameParticipant
        {
            Id = Guid.NewGuid(),
            GameId = game.Id,
            UserId = userId,
            Role = GameRole.GM,
            JoinedAt = DateTimeOffset.UtcNow,
        };

        _db.GameParticipants.Add(participant);
        await _db.SaveChangesAsync();

        return new GameDto(game.Id, game.Name, game.Description, game.CreatedAt, "GM");
    }

    public async Task<IReadOnlyList<GameDto>> GetGamesForUserAsync(string userId)
    {
        return await _db.GameParticipants
            .Where(gp => gp.UserId == userId)
            .Include(gp => gp.Game)
            .Select(gp => new GameDto(
                gp.Game.Id,
                gp.Game.Name,
                gp.Game.Description,
                gp.Game.CreatedAt,
                gp.Role.ToString()))
            .ToListAsync();
    }

    public async Task<bool> IsGmAsync(string userId, Guid gameId)
    {
        return await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == userId && gp.GameId == gameId && gp.Role == GameRole.GM);
    }

    public async Task<bool> IsParticipantAsync(string userId, Guid gameId)
    {
        return await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == userId && gp.GameId == gameId);
    }
}
