// backend/HeistLog.Infrastructure/Services/ClockService.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class ClockService(AppDbContext db) : IClockService
{
    private static ClockDto ToDto(Clock c) => new(
        c.Id, c.GameId, c.Name, c.SegmentCount, c.CurrentValue,
        c.IsVisibleToPlayers, c.IsTemporary, c.CreatedAt);

    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        if (!isGm) throw new UnauthorizedAccessException();
    }

    private async Task<Clock> GetClockInGameAsync(Guid gameId, Guid clockId)
    {
        return await db.Clocks
            .FirstOrDefaultAsync(c => c.Id == clockId && c.GameId == gameId)
            ?? throw new KeyNotFoundException($"Clock {clockId} not found in game {gameId}");
    }

    public async Task<ClockDto> CreateClockAsync(
        Guid gameId, string userId, string name,
        int segmentCount, int currentValue, bool isVisibleToPlayers, bool isTemporary)
    {
        await EnsureGmAsync(gameId, userId);
        var clock = new Clock
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            Name = name,
            SegmentCount = segmentCount,
            CurrentValue = Math.Clamp(currentValue, 0, segmentCount),
            IsVisibleToPlayers = isVisibleToPlayers,
            IsTemporary = isTemporary,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Clocks.Add(clock);
        await db.SaveChangesAsync();
        return ToDto(clock);
    }

    public async Task<ClockUpdateResult> UpdateClockAsync(
        Guid gameId, Guid clockId, string userId,
        string name, int segmentCount, int currentValue, bool isVisibleToPlayers, bool isTemporary)
    {
        await EnsureGmAsync(gameId, userId);
        var clock = await GetClockInGameAsync(gameId, clockId);
        var wasVisible = clock.IsVisibleToPlayers;
        clock.Name = name;
        clock.SegmentCount = segmentCount;
        clock.CurrentValue = Math.Clamp(currentValue, 0, segmentCount);
        clock.IsVisibleToPlayers = isVisibleToPlayers;
        clock.IsTemporary = isTemporary;
        await db.SaveChangesAsync();
        return new ClockUpdateResult(ToDto(clock), wasVisible);
    }

    public async Task DeleteClockAsync(Guid gameId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var clock = await GetClockInGameAsync(gameId, clockId);
        db.Clocks.Remove(clock);
        await db.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Guid>> DeleteTemporaryAsync(Guid gameId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var clocks = await db.Clocks
            .Where(c => c.GameId == gameId && c.IsTemporary)
            .ToListAsync();
        var ids = clocks.Select(c => c.Id).ToList();
        db.Clocks.RemoveRange(clocks);
        await db.SaveChangesAsync();
        return ids.AsReadOnly();
    }

    public async Task<ClockDto> IncrementAsync(Guid gameId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var clock = await GetClockInGameAsync(gameId, clockId);
        clock.CurrentValue = Math.Min(clock.CurrentValue + 1, clock.SegmentCount);
        await db.SaveChangesAsync();
        return ToDto(clock);
    }

    public async Task<ClockDto> DecrementAsync(Guid gameId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var clock = await GetClockInGameAsync(gameId, clockId);
        clock.CurrentValue = Math.Max(clock.CurrentValue - 1, 0);
        await db.SaveChangesAsync();
        return ToDto(clock);
    }
}
