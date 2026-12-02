using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class FactionService(AppDbContext db) : IFactionService
{
    private string _contentRootPath = string.Empty;
    public void SetContentRootPath(string path) => _contentRootPath = path;

    // ── access ────────────────────────────────────────────────────────────────

    private async Task<bool> EnsureParticipantAsync(Guid gameId, string userId)
    {
        var (isParticipant, isGm) = await EntityHelpers.GetRoleAsync(db, gameId, userId);
        if (!isParticipant) throw new UnauthorizedAccessException();
        return isGm;
    }

    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        if (!await EnsureParticipantAsync(gameId, userId)) throw new UnauthorizedAccessException();
    }

    private IQueryable<Faction> Factions(Guid gameId) =>
        db.GameEntities.OfType<Faction>().Where(f => f.GameId == gameId);

    // Loads a faction with everything its page shows. A hidden faction is "not found" for a non-GM.
    private async Task<Faction> LoadAsync(Guid gameId, Guid factionId, bool isGm)
    {
        var faction = await Factions(gameId)
            .Include(f => f.Notes).ThenInclude(n => n.Author)
            .Include(f => f.ClockLinks).ThenInclude(cl => cl.Clock)
            .FirstOrDefaultAsync(f => f.Id == factionId)
            ?? throw new KeyNotFoundException();
        if (faction.IsHiddenFromPlayers && !isGm) throw new KeyNotFoundException();
        return faction;
    }

    private async Task<FactionDto> ToDtoAsync(Faction f, string userId, bool isGm) => new(
        f.Id, f.Name, f.Description, EntityHelpers.ImageUrl(f),
        f.IsHiddenFromPlayers, f.CrewStatus,
        EntityHelpers.FilterNotes(f.Notes, userId),
        EntityHelpers.MapClocks(f.ClockLinks, isGm),
        await MembersAsync(f.Id, isGm),
        await OutgoingAsync(f, isGm),
        await IncomingAsync(f, isGm),
        await SheetIdAsync(f));

    private Task<IReadOnlyList<FactionMemberDto>> MembersAsync(Guid factionId, bool isGm) =>
        Task.FromResult<IReadOnlyList<FactionMemberDto>>([]);

    private Task<IReadOnlyList<FactionRelationDto>> OutgoingAsync(Faction f, bool isGm) =>
        Task.FromResult<IReadOnlyList<FactionRelationDto>>([]);

    private Task<IReadOnlyList<FactionRelationDto>> IncomingAsync(Faction f, bool isGm) =>
        Task.FromResult<IReadOnlyList<FactionRelationDto>>([]);

    private Task<Guid?> SheetIdAsync(Faction f) => Task.FromResult<Guid?>(null);

    // GM view of a faction after a GM write, plus whether players should hear about it.
    private async Task<FactionResult> GmResultAsync(Guid gameId, Guid factionId, string userId, bool wasVisible)
    {
        var f = await LoadAsync(gameId, factionId, isGm: true);
        return new FactionResult(await ToDtoAsync(f, userId, isGm: true), wasVisible || !f.IsHiddenFromPlayers);
    }

    // ── list / get ───────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<FactionSummaryDto>> ListAsync(Guid gameId, string userId)
    {
        var isGm = await EnsureParticipantAsync(gameId, userId);
        return await Factions(gameId)
            .Where(f => isGm || !f.IsHiddenFromPlayers)
            .OrderBy(f => f.Name)
            .Select(f => new FactionSummaryDto(
                f.Id, f.Name, f.Description,
                f.ImagePath != null ? "/" + f.ImagePath : null,
                f.IsHiddenFromPlayers, f.CrewStatus,
                f.Members.Count(m => isGm || !m.Person.IsHiddenFromPlayers)))
            .ToListAsync();
    }

    public async Task<FactionDto> GetAsync(Guid gameId, Guid factionId, string userId)
    {
        var isGm = await EnsureParticipantAsync(gameId, userId);
        return await ToDtoAsync(await LoadAsync(gameId, factionId, isGm), userId, isGm);
    }

    // ── GM writes ────────────────────────────────────────────────────────────

    public async Task<FactionResult> CreateAsync(Guid gameId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var faction = new Faction
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            Name = name.Trim(),
            Description = description,
            CreatedById = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.GameEntities.Add(faction);
        await db.SaveChangesAsync();
        return await GmResultAsync(gameId, faction.Id, userId, wasVisible: true);
    }

    public async Task<FactionResult> UpdateAsync(Guid gameId, Guid factionId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        var wasVisible = !f.IsHiddenFromPlayers;
        f.Name = name.Trim();
        f.Description = description;
        await db.SaveChangesAsync();
        return await GmResultAsync(gameId, factionId, userId, wasVisible);
    }

    public async Task<FactionResult> SetHiddenAsync(Guid gameId, Guid factionId, string userId, bool isHidden)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        f.IsHiddenFromPlayers = isHidden;
        await db.SaveChangesAsync();
        // Showing or hiding always changes what players see.
        var result = await GmResultAsync(gameId, factionId, userId, wasVisible: true);
        return result with { NotifyPlayers = true };
    }

    public async Task<FactionChange> DeleteAsync(Guid gameId, Guid factionId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await Factions(gameId).FirstOrDefaultAsync(x => x.Id == factionId)
            ?? throw new KeyNotFoundException();
        var wasVisible = !f.IsHiddenFromPlayers;
        var imagePath = f.ImagePath;
        db.GameEntities.Remove(f);
        await db.SaveChangesAsync();
        if (imagePath != null) EntityHelpers.DeleteImageFile(_contentRootPath, imagePath);
        return new FactionChange(wasVisible);
    }

    public async Task<FactionResult> UploadImageAsync(Guid gameId, Guid factionId, string userId, Stream image, string extension)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        await EntityHelpers.WriteImageAsync(db, _contentRootPath, f, image, extension);
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> DeleteImageAsync(Guid gameId, Guid factionId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        if (f.ImagePath != null)
        {
            EntityHelpers.DeleteImageFile(_contentRootPath, f.ImagePath);
            f.ImagePath = null;
            await db.SaveChangesAsync();
        }
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> LinkClockAsync(Guid gameId, Guid factionId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        if (!await db.Clocks.AnyAsync(c => c.Id == clockId && c.GameId == gameId))
            throw new KeyNotFoundException();
        if (!await db.EntityClockLinks.AnyAsync(l => l.EntityId == factionId && l.ClockId == clockId))
        {
            db.EntityClockLinks.Add(new EntityClockLink { EntityId = factionId, ClockId = clockId });
            await db.SaveChangesAsync();
        }
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> UnlinkClockAsync(Guid gameId, Guid factionId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        var link = await db.EntityClockLinks.FirstOrDefaultAsync(l => l.EntityId == factionId && l.ClockId == clockId);
        if (link != null)
        {
            db.EntityClockLinks.Remove(link);
            await db.SaveChangesAsync();
        }
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    // ── notes (GM and players) ───────────────────────────────────────────────

    public async Task<FactionNoteResult> AddNoteAsync(Guid gameId, Guid factionId, string userId, string content, string visibility)
    {
        var isGm = await EnsureParticipantAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm);
        if (!Enum.TryParse<NoteVisibility>(visibility, ignoreCase: true, out var vis))
            throw new ArgumentException($"Invalid visibility: {visibility}");
        var author = await db.Users.FirstOrDefaultAsync(u => u.Id == userId) ?? throw new KeyNotFoundException();

        var note = new EntityNote
        {
            Id = Guid.NewGuid(),
            EntityId = factionId,
            AuthorId = userId,
            Content = content,
            Visibility = vis,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.EntityNotes.Add(note);
        await db.SaveChangesAsync();

        var dto = new EntityNoteDto(note.Id, note.Content, note.Visibility.ToString(),
            note.AuthorId, author.DisplayName, note.CreatedAt);
        return new FactionNoteResult(dto, vis == NoteVisibility.Public && !f.IsHiddenFromPlayers);
    }

    public async Task<FactionNoteDeleteResult> DeleteNoteAsync(Guid gameId, Guid factionId, Guid noteId, string userId)
    {
        var isGm = await EnsureParticipantAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm);
        var note = await db.EntityNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.EntityId == factionId)
            ?? throw new KeyNotFoundException();
        if (note.AuthorId != userId && !isGm) throw new UnauthorizedAccessException();

        var deleted = new EntityNoteDeleteResult(note.Id, note.EntityId, note.Visibility.ToString(), note.AuthorId);
        db.EntityNotes.Remove(note);
        await db.SaveChangesAsync();
        return new FactionNoteDeleteResult(deleted, note.Visibility == NoteVisibility.Public && !f.IsHiddenFromPlayers);
    }
}
