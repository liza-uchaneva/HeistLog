using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class EntityLinkService(AppDbContext db) : IEntityLinkService
{
    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        var (_, isGm) = await EntityHelpers.GetRoleAsync(db, gameId, userId);
        if (!isGm) throw new UnauthorizedAccessException();
    }

    // Validates the input and both ends; returns the normalised label and colour and whether
    // both ends are visible to players. Unknown/other-game ends → 404; a place → 400.
    private async Task<(string Label, string Color, bool BothVisible)> CheckAsync(Guid gameId, EntityLinkInput input)
    {
        var label = (input.Label ?? "").Trim();
        if (label.Length == 0) throw new ArgumentException("A link needs some text.");
        if (label.Length > 100) throw new ArgumentException("Link text can be at most 100 characters.");
        var color = (input.Color ?? "").Trim().ToLowerInvariant();
        if (!LinkColors.All.Contains(color))
            throw new ArgumentException($"Colour must be one of: {string.Join(", ", LinkColors.All)}.");
        if (input.FromId == input.ToId) throw new ArgumentException("Something can't be linked to itself.");

        var ends = await db.GameEntities
            .Where(e => e.GameId == gameId && (e.Id == input.FromId || e.Id == input.ToId))
            .ToListAsync();
        if (ends.Count != 2) throw new KeyNotFoundException();
        if (ends.Any(e => e is not (Person or Faction)))
            throw new ArgumentException("Only people and factions can be linked.");
        return (label, color, ends.All(e => !e.IsHiddenFromPlayers));
    }

    private async Task<bool> PlayerVisibleAsync(EntityLink l) =>
        !l.IsHiddenFromPlayers && !await db.GameEntities.AnyAsync(e =>
            (e.Id == l.FromEntityId || e.Id == l.ToEntityId) && e.IsHiddenFromPlayers);

    private async Task<EntityLink> FindAsync(Guid gameId, Guid linkId) =>
        await db.EntityLinks.FirstOrDefaultAsync(l => l.Id == linkId && l.GameId == gameId)
            ?? throw new KeyNotFoundException();

    public async Task<EntityLinkResult> CreateAsync(Guid gameId, string userId, EntityLinkInput input)
    {
        await EnsureGmAsync(gameId, userId);
        var (label, color, bothVisible) = await CheckAsync(gameId, input);
        var link = new EntityLink
        {
            Id = Guid.NewGuid(), GameId = gameId,
            FromEntityId = input.FromId, ToEntityId = input.ToId,
            Label = label, Color = color, IsMutual = input.IsMutual,
            IsHiddenFromPlayers = input.IsHiddenFromPlayers, CreatedAt = DateTime.UtcNow,
        };
        db.EntityLinks.Add(link);
        await db.SaveChangesAsync();
        return new EntityLinkResult(link.Id, bothVisible && !link.IsHiddenFromPlayers);
    }

    public async Task<EntityLinkResult> UpdateAsync(Guid gameId, Guid linkId, string userId, EntityLinkInput input)
    {
        await EnsureGmAsync(gameId, userId);
        var link = await FindAsync(gameId, linkId);
        var wasVisible = await PlayerVisibleAsync(link);
        var (label, color, bothVisible) = await CheckAsync(gameId, input);
        link.FromEntityId = input.FromId;
        link.ToEntityId = input.ToId;
        link.Label = label;
        link.Color = color;
        link.IsMutual = input.IsMutual;
        link.IsHiddenFromPlayers = input.IsHiddenFromPlayers;
        await db.SaveChangesAsync();
        return new EntityLinkResult(link.Id, wasVisible || (bothVisible && !link.IsHiddenFromPlayers));
    }

    public async Task<EntityLinkResult> DeleteAsync(Guid gameId, Guid linkId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var link = await FindAsync(gameId, linkId);
        var wasVisible = await PlayerVisibleAsync(link);
        db.EntityLinks.Remove(link);
        await db.SaveChangesAsync();
        return new EntityLinkResult(link.Id, wasVisible);
    }
}
