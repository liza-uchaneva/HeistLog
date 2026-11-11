using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class PlaybookService(AppDbContext db) : IPlaybookService
{
    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        var ok = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        if (!ok) throw new UnauthorizedAccessException();
    }

    private async Task EnsureParticipantAsync(Guid gameId, string userId)
    {
        var ok = await db.GameParticipants.AnyAsync(p => p.GameId == gameId && p.UserId == userId);
        if (!ok) throw new UnauthorizedAccessException();
    }

    public async Task<IReadOnlyList<PlaybookDto>> ListAsync(Guid gameId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        return await db.GamePlaybooks
            .Where(p => p.GameId == gameId)
            .OrderBy(p => p.SortOrder)
            .Select(p => new PlaybookDto(p.Id, p.TemplateId, p.Template.Name, p.SortOrder))
            .ToListAsync();
    }

    public async Task<PlaybookDto> AddAsync(Guid gameId, string userId, Guid templateId)
    {
        await EnsureGmAsync(gameId, userId);
        var t = await db.SheetTemplates.FirstOrDefaultAsync(x => x.Id == templateId && !x.IsDeleted)
            ?? throw new KeyNotFoundException();
        if (t.SheetType != "character")
            throw new ArgumentException("Only character templates can be added as playbooks.");
        if (await db.GamePlaybooks.AnyAsync(p => p.GameId == gameId && p.TemplateId == templateId))
            throw new ArgumentException("That playbook is already in this game.");

        var maxOrder = await db.GamePlaybooks
            .Where(p => p.GameId == gameId)
            .Select(p => (int?)p.SortOrder)
            .MaxAsync() ?? -1;

        var pb = new GamePlaybook
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            TemplateId = templateId,
            SortOrder = maxOrder + 1,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.GamePlaybooks.Add(pb);
        await db.SaveChangesAsync();
        return new PlaybookDto(pb.Id, t.Id, t.Name, pb.SortOrder);
    }

    public async Task RemoveAsync(Guid gameId, string userId, Guid playbookId)
    {
        await EnsureGmAsync(gameId, userId);
        var pb = await db.GamePlaybooks
            .FirstOrDefaultAsync(p => p.Id == playbookId && p.GameId == gameId)
            ?? throw new KeyNotFoundException();
        db.GamePlaybooks.Remove(pb);
        await db.SaveChangesAsync();
    }
}
