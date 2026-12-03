using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HeistLog.Infrastructure.Services;

public class FactionService(AppDbContext db, ISheetService sheets, IImageStore images, ILogger<FactionService> log) : IFactionService
{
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
            .Include(f => f.OutgoingLinks).ThenInclude(l => l.To)
            .Include(f => f.IncomingLinks).ThenInclude(l => l.From)
            .AsSplitQuery()
            .FirstOrDefaultAsync(f => f.Id == factionId)
            ?? throw new KeyNotFoundException();
        if (faction.IsHiddenFromPlayers && !isGm) throw new KeyNotFoundException();
        return faction;
    }

    private async Task<FactionDto> ToDtoAsync(Faction f, string userId, bool isGm) => new(
        f.Id, f.Name, f.Description, EntityHelpers.ImageUrl(images, f),
        f.IsHiddenFromPlayers, f.CrewStatus,
        EntityHelpers.FilterNotes(f.Notes, userId),
        EntityHelpers.MapClocks(f.ClockLinks, isGm),
        await MembersAsync(f.Id, isGm),
        EntityHelpers.MapLinks(f, isGm),
        await SheetIdAsync(f));

    // A non-GM never sees hidden people in a member list.
    private async Task<IReadOnlyList<FactionMemberDto>> MembersAsync(Guid factionId, bool isGm) =>
        (await db.FactionMembers
            .Where(m => m.FactionId == factionId && (isGm || (!m.IsHiddenFromPlayers && !m.Person.IsHiddenFromPlayers)))
            .OrderBy(m => m.Person.Name)
            .Select(m => new { m.PersonId, m.Person.Name, m.Person.ImagePath, PersonHidden = m.Person.IsHiddenFromPlayers, m.IsHiddenFromPlayers })
            .ToListAsync())
            .Select(m => new FactionMemberDto(
                m.PersonId, m.Name, EntityHelpers.ImageUrl(images, m.ImagePath), m.PersonHidden, m.IsHiddenFromPlayers))
            .ToList();

    private static void CheckStatus(int value)
    {
        if (value is < -3 or > 3) throw new ArgumentException("Status must be between -3 and +3.");
    }

    private async Task<Guid?> SheetIdAsync(Faction f)
    {
        var owner = f.Id.ToString();
        return await db.SheetInstances
            .Where(i => i.GameId == f.GameId && i.OwnerType == "faction" && i.OwnerId == owner)
            .Select(i => (Guid?)i.Id)
            .FirstOrDefaultAsync();
    }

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
        return (await Factions(gameId)
            .Where(f => isGm || !f.IsHiddenFromPlayers)
            .OrderBy(f => f.Name)
            .Select(f => new
            {
                f.Id, f.Name, f.Description, f.ImagePath, f.IsHiddenFromPlayers, f.CrewStatus,
                MemberCount = f.Members.Count(m => isGm || (!m.IsHiddenFromPlayers && !m.Person.IsHiddenFromPlayers)),
            })
            .ToListAsync())
            .Select(f => new FactionSummaryDto(
                f.Id, f.Name, f.Description, EntityHelpers.ImageUrl(images, f.ImagePath),
                f.IsHiddenFromPlayers, f.CrewStatus, f.MemberCount))
            .ToList();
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
        var templateId = await db.Games.Where(g => g.Id == gameId).Select(g => g.FactionTemplateId).FirstOrDefaultAsync();

        // The faction and its sheet are created together or not at all.
        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            db.GameEntities.Add(faction);
            await db.SaveChangesAsync();
            if (templateId is { } tid)
                await sheets.CreateFactionSheetAsync(gameId, userId, tid, faction.Id);
            await tx.CommitAsync();
        }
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
        var owner = factionId.ToString();
        // Sheet values and sheet notes cascade from the instance.
        db.SheetInstances.RemoveRange(
            await db.SheetInstances.Where(i => i.GameId == gameId && i.OwnerType == "faction" && i.OwnerId == owner).ToListAsync());
        db.GameEntities.Remove(f);
        await db.SaveChangesAsync();
        if (imagePath != null) await EntityHelpers.DeleteImageQuietlyAsync(images, log, imagePath);
        return new FactionChange(wasVisible);
    }

    public async Task<FactionResult> UploadImageAsync(Guid gameId, Guid factionId, string userId, Stream image, string extension)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        await EntityHelpers.WriteImageAsync(db, images, log, f, image, extension);
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> DeleteImageAsync(Guid gameId, Guid factionId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        if (f.ImagePath != null)
        {
            var key = f.ImagePath;
            f.ImagePath = null;
            await db.SaveChangesAsync();
            await EntityHelpers.DeleteImageQuietlyAsync(images, log, key);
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

    // ── crew status and relationships ───────────────────────────────────────

    public async Task<FactionResult> SetCrewStatusAsync(Guid gameId, Guid factionId, string userId, int value)
    {
        await EnsureGmAsync(gameId, userId);
        CheckStatus(value);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        f.CrewStatus = value;
        await db.SaveChangesAsync();
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    // ── graph ────────────────────────────────────────────────────────────────

    public async Task<FactionGraphDto> GetGraphAsync(Guid gameId, string userId)
    {
        var isGm = await EnsureParticipantAsync(gameId, userId);
        var factions = await Factions(gameId)
            .Where(f => isGm || !f.IsHiddenFromPlayers)
            .OrderBy(f => f.Name)
            .Select(f => new { f.Id, f.Name, f.ImagePath, f.IsHiddenFromPlayers, f.CrewStatus, f.MapX, f.MapY })
            .ToListAsync();
        var people = await db.GameEntities.OfType<Person>()
            .Where(p => p.GameId == gameId && (isGm || !p.IsHiddenFromPlayers))
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.ImagePath, p.IsHiddenFromPlayers, p.IsOnMap, p.MapX, p.MapY })
            .ToListAsync();
        var visibleIds = factions.Select(f => f.Id).Concat(people.Select(p => p.Id)).ToHashSet();

        // Links the viewer may see: both ends visible to them (and, for players, not hidden).
        var links = (await db.EntityLinks
                .Where(l => l.GameId == gameId && (isGm || !l.IsHiddenFromPlayers))
                .OrderBy(l => l.CreatedAt).ThenBy(l => l.Id)
                .Select(l => new { l.Id, l.FromEntityId, l.ToEntityId, l.Label, l.Color, l.IsMutual, l.IsHiddenFromPlayers })
                .ToListAsync())
            .Where(l => visibleIds.Contains(l.FromEntityId) && visibleIds.Contains(l.ToEntityId))
            .ToList();
        var linked = links.SelectMany(l => new[] { l.FromEntityId, l.ToEntityId }).ToHashSet();
        var mapPeople = people.Where(p => p.IsOnMap || linked.Contains(p.Id)).ToList();

        // Faction badges for the people on the map, filtered like person cards.
        var personIds = mapPeople.Select(p => p.Id).ToList();
        var badges = (await db.FactionMembers
                .Where(m => personIds.Contains(m.PersonId)
                    && (isGm || (!m.IsHiddenFromPlayers && !m.Faction.IsHiddenFromPlayers)))
                .Select(m => new { m.PersonId, m.FactionId, m.Faction.Name, m.Faction.ImagePath })
                .ToListAsync())
            .GroupBy(m => m.PersonId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<FactionBadgeDto>)g
                .OrderBy(m => m.Name)
                .Select(m => new FactionBadgeDto(m.FactionId, m.Name, EntityHelpers.ImageUrl(images, m.ImagePath)))
                .ToList());

        var crewPos = await db.Games.Where(g => g.Id == gameId)
            .Select(g => new { g.CrewMapX, g.CrewMapY })
            .FirstAsync();
        var nodes = new List<FactionGraphNodeDto>
        {
            new("crew", "crew", "Crew", null, IsHidden: false, crewPos.CrewMapX, crewPos.CrewMapY, IsOnMap: false, []),
        };
        nodes.AddRange(factions.Select(f => new FactionGraphNodeDto(
            f.Id.ToString(), "faction", f.Name, EntityHelpers.ImageUrl(images, f.ImagePath),
            IsHidden: isGm && f.IsHiddenFromPlayers, f.MapX, f.MapY, IsOnMap: false, [])));
        nodes.AddRange(mapPeople.Select(p => new FactionGraphNodeDto(
            p.Id.ToString(), "person", p.Name, EntityHelpers.ImageUrl(images, p.ImagePath),
            IsHidden: isGm && p.IsHiddenFromPlayers, p.MapX, p.MapY, p.IsOnMap,
            badges.GetValueOrDefault(p.Id) ?? [])));

        var edges = links
            .Select(l => new FactionGraphEdgeDto(
                l.Id.ToString(), "link", l.FromEntityId.ToString(), l.ToEntityId.ToString(), null,
                l.Label, l.Color, l.IsMutual, IsHidden: isGm && l.IsHiddenFromPlayers))
            .Concat(factions.Where(f => f.CrewStatus != 0)
                .Select(f => new FactionGraphEdgeDto(
                    $"crew|{f.Id}", "crew", "crew", f.Id.ToString(), f.CrewStatus,
                    null, null, IsMutual: false, IsHidden: false)))
            .ToList();
        return new FactionGraphDto(nodes, edges);
    }

    public async Task<FactionChange> SetPersonOnMapAsync(Guid gameId, string userId, Guid personId, bool onMap)
    {
        await EnsureGmAsync(gameId, userId);
        var p = await db.GameEntities.OfType<Person>().FirstOrDefaultAsync(x => x.Id == personId && x.GameId == gameId)
            ?? throw new KeyNotFoundException();
        p.IsOnMap = onMap;
        await db.SaveChangesAsync();
        return new FactionChange(!p.IsHiddenFromPlayers);
    }

    public async Task<FactionChange> SetMapPositionAsync(Guid gameId, string userId, string nodeId, double x, double y)
    {
        await EnsureGmAsync(gameId, userId);
        if (!double.IsFinite(x) || !double.IsFinite(y))
            throw new ArgumentException("Map position must be finite numbers.");

        if (nodeId == "crew")
        {
            var game = await db.Games.FirstAsync(g => g.Id == gameId);
            game.CrewMapX = x;
            game.CrewMapY = y;
            await db.SaveChangesAsync();
            return new FactionChange(NotifyPlayers: true);
        }

        if (!Guid.TryParse(nodeId, out var entityId)) throw new KeyNotFoundException();
        var e = await db.GameEntities
            .FirstOrDefaultAsync(g => g.Id == entityId && g.GameId == gameId && (g is Faction || g is Person))
            ?? throw new KeyNotFoundException();
        e.MapX = x;
        e.MapY = y;
        await db.SaveChangesAsync();
        return new FactionChange(!e.IsHiddenFromPlayers);
    }

    // ── template ─────────────────────────────────────────────────────────────

    public async Task<FactionTemplateDto?> GetTemplateAsync(Guid gameId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        return await db.Games
            .Where(g => g.Id == gameId && g.FactionTemplateId != null)
            .Select(g => new FactionTemplateDto(g.FactionTemplate!.Id, g.FactionTemplate.Name))
            .FirstOrDefaultAsync();
    }

    public async Task SetTemplateAsync(Guid gameId, string userId, Guid templateId)
    {
        await EnsureGmAsync(gameId, userId);
        var template = await db.SheetTemplates.FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted)
            ?? throw new ArgumentException("That template doesn't exist.");
        if (template.SheetType != "faction")
            throw new ArgumentException("Only faction templates (sheet_type: faction) can be used for factions.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var game = await db.Games.FirstAsync(g => g.Id == gameId);
        game.FactionTemplateId = templateId;
        await db.SaveChangesAsync();
        await sheets.ApplyFactionTemplateAsync(gameId, userId, templateId);
        await tx.CommitAsync();
    }

    // ── members ──────────────────────────────────────────────────────────────

    // Idempotent: adding an existing member changes nothing.
    public async Task<FactionResult> AddMemberAsync(Guid gameId, Guid factionId, Guid personId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        if (!await db.GameEntities.OfType<Person>().AnyAsync(p => p.Id == personId && p.GameId == gameId))
            throw new KeyNotFoundException();
        if (!await db.FactionMembers.AnyAsync(m => m.FactionId == factionId && m.PersonId == personId))
        {
            db.FactionMembers.Add(new FactionMember { FactionId = factionId, PersonId = personId, CreatedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> RemoveMemberAsync(Guid gameId, Guid factionId, Guid personId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        var member = await db.FactionMembers.FirstOrDefaultAsync(m => m.FactionId == factionId && m.PersonId == personId)
            ?? throw new KeyNotFoundException();
        db.FactionMembers.Remove(member);
        await db.SaveChangesAsync();
        return await GmResultAsync(gameId, factionId, userId, !f.IsHiddenFromPlayers);
    }

    public async Task<FactionResult> SetMemberHiddenAsync(Guid gameId, Guid factionId, Guid personId, string userId, bool isHidden)
    {
        await EnsureGmAsync(gameId, userId);
        var f = await LoadAsync(gameId, factionId, isGm: true);
        var member = await db.FactionMembers.FirstOrDefaultAsync(m => m.FactionId == factionId && m.PersonId == personId)
            ?? throw new KeyNotFoundException();
        member.IsHiddenFromPlayers = isHidden;
        await db.SaveChangesAsync();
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
