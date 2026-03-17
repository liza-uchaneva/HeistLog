// backend/HeistLog.Infrastructure/Services/ObserverLinkService.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class ObserverLinkService : IObserverLinkService
{
    private readonly AppDbContext _db;

    public ObserverLinkService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ObserverLinkDto> GenerateObserverLinkAsync(string gmUserId, Guid gameId)
    {
        var isGm = await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == gmUserId
                         && gp.GameId == gameId
                         && gp.Role == GameRole.GM);

        if (!isGm)
            throw new UnauthorizedAccessException("Only the GM can generate observer links.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        // Revoke all existing active links for this game
        var existingLinks = await _db.ObserverLinks
            .Where(ol => ol.GameId == gameId && !ol.IsRevoked)
            .ToListAsync();

        foreach (var existing in existingLinks)
        {
            existing.IsRevoked = true;
            existing.RevokedAt = DateTimeOffset.UtcNow;
        }

        var link = new ObserverLink
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            Token = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow,
            IsRevoked = false,
        };

        _db.ObserverLinks.Add(link);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return new ObserverLinkDto(link.Id, link.GameId, link.Token, link.CreatedAt, link.IsRevoked);
    }

    public async Task RevokeObserverLinkAsync(string gmUserId, Guid gameId)
    {
        var isGm = await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == gmUserId
                         && gp.GameId == gameId
                         && gp.Role == GameRole.GM);

        if (!isGm)
            throw new UnauthorizedAccessException("Only the GM can revoke observer links.");

        var activeLinks = await _db.ObserverLinks
            .Where(ol => ol.GameId == gameId && !ol.IsRevoked)
            .ToListAsync();

        foreach (var link in activeLinks)
        {
            link.IsRevoked = true;
            link.RevokedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<bool> ValidateObserverTokenAsync(Guid token, Guid gameId)
    {
        return await _db.ObserverLinks
            .AnyAsync(ol => ol.Token == token && ol.GameId == gameId && !ol.IsRevoked);
    }
}
