// backend/HeistLog.Infrastructure/Services/GameService.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HeistLog.Infrastructure.Services;

public class GameService : IGameService
{
    private readonly AppDbContext _db;
    private readonly IImageStore _images;
    private readonly ILogger<GameService> _log;

    public GameService(AppDbContext db, IImageStore images, ILogger<GameService> log)
    {
        _db = db;
        _images = images;
        _log = log;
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

    public async Task<GameDetailDto?> GetGameAsync(string userId, Guid gameId)
    {
        // Check caller is a participant and load their role
        var callerParticipant = await _db.GameParticipants
            .Include(gp => gp.Game)
            .FirstOrDefaultAsync(gp => gp.UserId == userId && gp.GameId == gameId);

        if (callerParticipant == null)
            return null;

        // Load all participants with their display names
        var participants = await _db.GameParticipants
            .Include(gp => gp.User)
            .Where(gp => gp.GameId == gameId)
            .Select(gp => new ParticipantDto(gp.UserId, gp.User.DisplayName ?? string.Empty, gp.Role.ToString()))
            .ToListAsync();

        var isGm = callerParticipant.Role == GameRole.GM;
        var clocks = await _db.Clocks
            .Where(c => c.GameId == gameId && (isGm || c.IsVisibleToPlayers))
            .OrderBy(c => c.CreatedAt)
            .Select(c => new ClockDto(
                c.Id, c.GameId, c.Name, c.SegmentCount, c.CurrentValue,
                c.IsVisibleToPlayers, c.IsTemporary, c.CreatedAt))
            .ToListAsync();

        return new GameDetailDto(
            callerParticipant.Game.Id,
            callerParticipant.Game.Name,
            callerParticipant.Game.Description,
            callerParticipant.Game.CreatedAt,
            callerParticipant.Role.ToString(),
            participants,
            clocks);
    }

    public async Task<GameDetailDto> UpdateGameAsync(string userId, Guid gameId, string name, string? description)
    {
        var participant = await _db.GameParticipants
            .Include(gp => gp.Game)
            .FirstOrDefaultAsync(gp => gp.UserId == userId && gp.GameId == gameId && gp.Role == GameRole.GM);

        if (participant == null) throw new UnauthorizedAccessException();

        participant.Game.Name = name;
        participant.Game.Description = description;
        await _db.SaveChangesAsync();

        return await GetGameAsync(userId, gameId) ?? throw new KeyNotFoundException();
    }

    public async Task DeleteGameAsync(string userId, Guid gameId)
    {
        if (!await IsGmAsync(userId, gameId)) throw new UnauthorizedAccessException();

        var game = await _db.Games.FindAsync(gameId);
        if (game == null) throw new KeyNotFoundException();

        // Everything the game owns cascades in the database; its pictures live in storage.
        _db.Games.Remove(game);
        await _db.SaveChangesAsync();
        try { await _images.DeletePrefixAsync($"uploads/{gameId}/"); }
        catch (Exception ex) { _log.LogWarning(ex, "Could not delete pictures of deleted game {GameId}", gameId); }
    }

    public async Task RemoveParticipantAsync(string userId, Guid gameId, string targetUserId)
    {
        if (!await IsGmAsync(userId, gameId)) throw new UnauthorizedAccessException();

        if (userId == targetUserId) throw new InvalidOperationException("Cannot remove yourself.");

        var participant = await _db.GameParticipants
            .FirstOrDefaultAsync(gp => gp.GameId == gameId && gp.UserId == targetUserId);

        if (participant == null) throw new KeyNotFoundException();

        _db.GameParticipants.Remove(participant);
        await _db.SaveChangesAsync();
    }

    public async Task LeaveGameAsync(string userId, Guid gameId)
    {
        var participant = await _db.GameParticipants
            .FirstOrDefaultAsync(gp => gp.GameId == gameId && gp.UserId == userId);

        if (participant == null) throw new KeyNotFoundException();

        if (participant.Role == GameRole.GM)
            throw new InvalidOperationException("GM cannot leave. Delete the game instead.");

        _db.GameParticipants.Remove(participant);
        await _db.SaveChangesAsync();
    }
}
