// backend/HeistLog.Infrastructure/Services/InviteService.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace HeistLog.Infrastructure.Services;

public class InviteService : IInviteService
{
    private readonly AppDbContext _db;

    public InviteService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PlayerInviteDto> GenerateInviteAsync(
        string gmUserId, Guid gameId, TimeSpan? expiry = null)
    {
        var isGm = await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == gmUserId
                         && gp.GameId == gameId
                         && gp.Role == GameRole.GM);

        if (!isGm)
            throw new UnauthorizedAccessException("Only the GM can generate invite links.");

        await using var tx = await _db.Database.BeginTransactionAsync();

        var invite = new PlayerInvite
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            CreatedByUserId = gmUserId,
            Token = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = expiry.HasValue ? DateTimeOffset.UtcNow.Add(expiry.Value) : null,
        };

        _db.PlayerInvites.Add(invite);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return new PlayerInviteDto(
            invite.Id, invite.GameId, invite.Token,
            invite.CreatedAt, invite.ExpiresAt, invite.UsedByUserId != null);
    }

    public async Task<GameDto> ConsumeInviteAsync(string userId, Guid token)
    {
        // Serializable isolation prevents two concurrent requests from both passing the
        // UsedByUserId == null check — one will succeed; the other gets a serialization error
        // which EF surfaces as DbUpdateException (Npgsql error code 40001).
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var invite = await _db.PlayerInvites
            .Include(pi => pi.Game)
            .FirstOrDefaultAsync(pi => pi.Token == token);

        if (invite == null)
            throw new KeyNotFoundException("Invite not found.");

        if (invite.UsedByUserId != null)
            throw new InvalidOperationException("This invite has already been used.");

        if (invite.ExpiresAt.HasValue && invite.ExpiresAt.Value < DateTimeOffset.UtcNow)
            throw new InvalidOperationException("This invite has expired.");

        var alreadyParticipant = await _db.GameParticipants
            .AnyAsync(gp => gp.UserId == userId && gp.GameId == invite.GameId);

        if (alreadyParticipant)
            throw new InvalidOperationException("You are already a participant in this game.");

        invite.UsedByUserId = userId;
        invite.UsedAt = DateTimeOffset.UtcNow;

        var participant = new GameParticipant
        {
            Id = Guid.NewGuid(),
            GameId = invite.GameId,
            UserId = userId,
            Role = GameRole.Player,
            JoinedAt = DateTimeOffset.UtcNow,
        };

        _db.GameParticipants.Add(participant);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return new GameDto(
            invite.Game.Id, invite.Game.Name, invite.Game.Description,
            invite.Game.CreatedAt, participant.Role.ToString());
    }
}
