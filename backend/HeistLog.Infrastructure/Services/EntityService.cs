using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class EntityService(AppDbContext db) : IEntityService
{
    private string _contentRootPath = string.Empty;
    public void SetContentRootPath(string path) => _contentRootPath = path;

    // ── private helpers ───────────────────────────────────────────────────────

    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        if (!isGm) throw new UnauthorizedAccessException();
    }

    private async Task<(bool isParticipant, bool isGm)> GetRoleAsync(Guid gameId, string userId)
    {
        var participant = await db.GameParticipants
            .FirstOrDefaultAsync(p => p.GameId == gameId && p.UserId == userId);
        if (participant == null) return (false, false);
        return (true, participant.Role == GameRole.GM);
    }

    private async Task<T> GetEntityInGameAsync<T>(Guid gameId, Guid entityId) where T : GameEntity
    {
        var entity = await db.GameEntities
            .OfType<T>()
            .Include(e => e.Notes)
                .ThenInclude(n => n.Author)
            .Include(e => e.ClockLinks)
                .ThenInclude(cl => cl.Clock)
            .FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId);
        return entity ?? throw new KeyNotFoundException($"Entity {entityId} not in game {gameId}");
    }

    private static IReadOnlyList<EntityNoteDto> FilterNotes(
        IEnumerable<EntityNote> notes, string userId, bool isGm)
        => notes
            .Where(n =>
                n.Visibility == NoteVisibility.Public ||
                (n.Visibility == NoteVisibility.GmOnly && isGm) ||
                (n.Visibility == NoteVisibility.Personal && n.AuthorId == userId))
            .OrderBy(n => n.CreatedAt)
            .Select(n => new EntityNoteDto(
                n.Id, n.Content, n.Visibility.ToString(),
                n.AuthorId, n.Author.DisplayName, n.CreatedAt))
            .ToList()
            .AsReadOnly();

    private static IReadOnlyList<LinkedClockDto> MapClocks(IEnumerable<EntityClockLink> links, bool isGm)
        => links
            .Where(l => isGm || l.Clock.IsVisibleToPlayers)
            .Select(l => new LinkedClockDto(
                l.Clock.Id, l.Clock.Name, l.Clock.CurrentValue, l.Clock.SegmentCount, l.Clock.IsTemporary))
            .ToList()
            .AsReadOnly();

    private static PersonDto ToPersonDto(GameEntity e, string userId, bool isGm) => new(
        e.Id, e.Name, e.Description,
        e.ImagePath != null ? $"/{e.ImagePath}" : null,
        e.IsHiddenFromPlayers,
        FilterNotes(e.Notes, userId, isGm),
        MapClocks(e.ClockLinks, isGm));

    private static PlaceDto ToPlaceDto(GameEntity e, string userId, bool isGm) => new(
        e.Id, e.Name, e.Description,
        e.ImagePath != null ? $"/{e.ImagePath}" : null,
        e.IsHiddenFromPlayers,
        FilterNotes(e.Notes, userId, isGm),
        MapClocks(e.ClockLinks, isGm));

    private async Task UploadImageInternalAsync(
        Guid gameId, Guid entityId, Stream imageStream, string extension)
    {
        var entity = await db.GameEntities
            .FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();

        var uploadsDir = Path.Combine(_contentRootPath, "uploads", gameId.ToString());
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{entityId}{extension}";
        var filePath = Path.Combine(uploadsDir, fileName);
        var oldImagePath = entity.ImagePath;

        // Write new file first
        await using var fs = File.Create(filePath);
        await imageStream.CopyToAsync(fs);

        // Update DB only after write succeeds
        entity.ImagePath = $"uploads/{gameId}/{fileName}";
        await db.SaveChangesAsync();

        // Delete old file only after DB is committed, and only if it's a different path
        if (oldImagePath != null && oldImagePath != entity.ImagePath)
        {
            var oldFile = Path.Combine(_contentRootPath, oldImagePath);
            if (File.Exists(oldFile)) File.Delete(oldFile);
        }
    }

    // ── People ────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<PersonDto>> GetPeopleAsync(Guid gameId, string userId)
    {
        var (isParticipant, isGm) = await GetRoleAsync(gameId, userId);
        if (!isParticipant) throw new UnauthorizedAccessException();

        var query = db.GameEntities.OfType<Person>()
            .Where(e => e.GameId == gameId)
            .Include(e => e.Notes).ThenInclude(n => n.Author)
            .Include(e => e.ClockLinks).ThenInclude(cl => cl.Clock)
            .AsQueryable();

        if (!isGm) query = query.Where(e => !e.IsHiddenFromPlayers);

        var entities = await query.OrderBy(e => e.CreatedAt).ToListAsync();
        return entities.Select(e => ToPersonDto(e, userId, isGm)).ToList().AsReadOnly();
    }

    public async Task<PersonDto> CreatePersonAsync(
        Guid gameId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var person = new Person
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            Name = name,
            Description = description,
            CreatedById = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.GameEntities.Add(person);
        await db.SaveChangesAsync();
        return ToPersonDto(person, userId, isGm: true);
    }

    public async Task<PersonDto> UpdatePersonAsync(
        Guid gameId, Guid entityId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await GetEntityInGameAsync<Person>(gameId, entityId);
        entity.Name = name;
        entity.Description = description;
        await db.SaveChangesAsync();
        return ToPersonDto(entity, userId, isGm: true);
    }

    public async Task<PersonVisibilityResult> TogglePersonVisibilityAsync(
        Guid gameId, Guid entityId, string userId, bool isHidden)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await GetEntityInGameAsync<Person>(gameId, entityId);
        var wasHidden = entity.IsHiddenFromPlayers;
        entity.IsHiddenFromPlayers = isHidden;
        await db.SaveChangesAsync();
        return new PersonVisibilityResult(ToPersonDto(entity, userId, isGm: true), wasHidden);
    }

    public async Task<PersonDto> UploadPersonImageAsync(
        Guid gameId, Guid entityId, string userId, Stream imageStream, string extension)
    {
        await EnsureGmAsync(gameId, userId);
        await UploadImageInternalAsync(gameId, entityId, imageStream, extension);
        return ToPersonDto(await GetEntityInGameAsync<Person>(gameId, entityId), userId, isGm: true);
    }

    public async Task<PersonDto> DeletePersonImageAsync(Guid gameId, Guid entityId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await db.GameEntities.FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();
        if (entity.ImagePath != null)
        {
            var filePath = Path.Combine(_contentRootPath, entity.ImagePath);
            if (File.Exists(filePath)) File.Delete(filePath);
            entity.ImagePath = null;
            await db.SaveChangesAsync();
        }
        return ToPersonDto(await GetEntityInGameAsync<Person>(gameId, entityId), userId, isGm: true);
    }

    public async Task<PersonClockResult> LinkClockToPersonAsync(
        Guid gameId, Guid entityId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        _ = await db.GameEntities.OfType<Person>()
            .FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();
        var clockExists = await db.Clocks.AnyAsync(c => c.Id == clockId && c.GameId == gameId);
        if (!clockExists) throw new KeyNotFoundException($"Clock {clockId} not in game {gameId}");
        var exists = await db.EntityClockLinks.AnyAsync(l => l.EntityId == entityId && l.ClockId == clockId);
        if (!exists)
        {
            db.EntityClockLinks.Add(new EntityClockLink { EntityId = entityId, ClockId = clockId });
            await db.SaveChangesAsync();
        }
        var entity = await GetEntityInGameAsync<Person>(gameId, entityId);
        return new PersonClockResult(
            GmView: ToPersonDto(entity, userId, isGm: true),
            PlayerView: ToPersonDto(entity, "", isGm: false));
    }

    public async Task<PersonClockResult> UnlinkClockFromPersonAsync(
        Guid gameId, Guid entityId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var link = await db.EntityClockLinks
            .FirstOrDefaultAsync(l => l.EntityId == entityId && l.ClockId == clockId);
        if (link != null)
        {
            db.EntityClockLinks.Remove(link);
            await db.SaveChangesAsync();
        }
        var entity = await GetEntityInGameAsync<Person>(gameId, entityId);
        return new PersonClockResult(
            GmView: ToPersonDto(entity, userId, isGm: true),
            PlayerView: ToPersonDto(entity, "", isGm: false));
    }

    // ── Places ────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<PlaceDto>> GetPlacesAsync(Guid gameId, string userId)
    {
        var (isParticipant, isGm) = await GetRoleAsync(gameId, userId);
        if (!isParticipant) throw new UnauthorizedAccessException();

        var query = db.GameEntities.OfType<Place>()
            .Where(e => e.GameId == gameId)
            .Include(e => e.Notes).ThenInclude(n => n.Author)
            .Include(e => e.ClockLinks).ThenInclude(cl => cl.Clock)
            .AsQueryable();

        if (!isGm) query = query.Where(e => !e.IsHiddenFromPlayers);

        var entities = await query.OrderBy(e => e.CreatedAt).ToListAsync();
        return entities.Select(e => ToPlaceDto(e, userId, isGm)).ToList().AsReadOnly();
    }

    public async Task<PlaceDto> CreatePlaceAsync(
        Guid gameId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var place = new Place
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            Name = name,
            Description = description,
            CreatedById = userId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.GameEntities.Add(place);
        await db.SaveChangesAsync();
        return ToPlaceDto(place, userId, isGm: true);
    }

    public async Task<PlaceDto> UpdatePlaceAsync(
        Guid gameId, Guid entityId, string userId, string name, string? description)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await GetEntityInGameAsync<Place>(gameId, entityId);
        entity.Name = name;
        entity.Description = description;
        await db.SaveChangesAsync();
        return ToPlaceDto(entity, userId, isGm: true);
    }

    public async Task<PlaceVisibilityResult> TogglePlaceVisibilityAsync(
        Guid gameId, Guid entityId, string userId, bool isHidden)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await GetEntityInGameAsync<Place>(gameId, entityId);
        var wasHidden = entity.IsHiddenFromPlayers;
        entity.IsHiddenFromPlayers = isHidden;
        await db.SaveChangesAsync();
        return new PlaceVisibilityResult(ToPlaceDto(entity, userId, isGm: true), wasHidden);
    }

    public async Task<PlaceDto> UploadPlaceImageAsync(
        Guid gameId, Guid entityId, string userId, Stream imageStream, string extension)
    {
        await EnsureGmAsync(gameId, userId);
        await UploadImageInternalAsync(gameId, entityId, imageStream, extension);
        return ToPlaceDto(await GetEntityInGameAsync<Place>(gameId, entityId), userId, isGm: true);
    }

    public async Task<PlaceDto> DeletePlaceImageAsync(Guid gameId, Guid entityId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await db.GameEntities.FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();
        if (entity.ImagePath != null)
        {
            var filePath = Path.Combine(_contentRootPath, entity.ImagePath);
            if (File.Exists(filePath)) File.Delete(filePath);
            entity.ImagePath = null;
            await db.SaveChangesAsync();
        }
        return ToPlaceDto(await GetEntityInGameAsync<Place>(gameId, entityId), userId, isGm: true);
    }

    public async Task<PlaceClockResult> LinkClockToPlaceAsync(
        Guid gameId, Guid entityId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        _ = await db.GameEntities.OfType<Place>()
            .FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();
        var clockExists = await db.Clocks.AnyAsync(c => c.Id == clockId && c.GameId == gameId);
        if (!clockExists) throw new KeyNotFoundException($"Clock {clockId} not in game {gameId}");
        var exists = await db.EntityClockLinks.AnyAsync(l => l.EntityId == entityId && l.ClockId == clockId);
        if (!exists)
        {
            db.EntityClockLinks.Add(new EntityClockLink { EntityId = entityId, ClockId = clockId });
            await db.SaveChangesAsync();
        }
        var entity = await GetEntityInGameAsync<Place>(gameId, entityId);
        return new PlaceClockResult(
            GmView: ToPlaceDto(entity, userId, isGm: true),
            PlayerView: ToPlaceDto(entity, "", isGm: false));
    }

    public async Task<PlaceClockResult> UnlinkClockFromPlaceAsync(
        Guid gameId, Guid entityId, Guid clockId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var link = await db.EntityClockLinks
            .FirstOrDefaultAsync(l => l.EntityId == entityId && l.ClockId == clockId);
        if (link != null)
        {
            db.EntityClockLinks.Remove(link);
            await db.SaveChangesAsync();
        }
        var entity = await GetEntityInGameAsync<Place>(gameId, entityId);
        return new PlaceClockResult(
            GmView: ToPlaceDto(entity, userId, isGm: true),
            PlayerView: ToPlaceDto(entity, "", isGm: false));
    }

    // ── Shared ────────────────────────────────────────────────────────────────

    public async Task<bool> DeleteEntityAsync(Guid gameId, Guid entityId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var entity = await db.GameEntities
            .FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();
        var wasVisible = !entity.IsHiddenFromPlayers;
        if (entity.ImagePath != null)
        {
            var filePath = Path.Combine(_contentRootPath, entity.ImagePath);
            if (File.Exists(filePath)) File.Delete(filePath);
        }
        db.GameEntities.Remove(entity);
        await db.SaveChangesAsync();
        return wasVisible;
    }

    public async Task<EntityNoteDto> AddNoteAsync(
        Guid gameId, Guid entityId, string userId, string content, string visibility)
    {
        var (isParticipant, _) = await GetRoleAsync(gameId, userId);
        if (!isParticipant) throw new UnauthorizedAccessException();

        _ = await db.GameEntities.FirstOrDefaultAsync(e => e.Id == entityId && e.GameId == gameId)
            ?? throw new KeyNotFoundException();

        if (!Enum.TryParse<NoteVisibility>(visibility, ignoreCase: true, out var vis))
            throw new ArgumentException($"Invalid visibility: {visibility}");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException();

        var note = new EntityNote
        {
            Id = Guid.NewGuid(),
            EntityId = entityId,
            AuthorId = userId,
            Content = content,
            Visibility = vis,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.EntityNotes.Add(note);
        await db.SaveChangesAsync();

        return new EntityNoteDto(note.Id, note.Content, note.Visibility.ToString(),
            note.AuthorId, user.DisplayName, note.CreatedAt);
    }

    public async Task<EntityNoteDeleteResult> DeleteNoteAsync(
        Guid gameId, Guid entityId, Guid noteId, string userId)
    {
        var (isParticipant, isGm) = await GetRoleAsync(gameId, userId);
        if (!isParticipant) throw new UnauthorizedAccessException();

        var note = await db.EntityNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.EntityId == entityId)
            ?? throw new KeyNotFoundException();

        var canDelete = isGm
            ? (note.Visibility == NoteVisibility.GmOnly || note.AuthorId == userId)
            : note.AuthorId == userId;

        if (!canDelete) throw new UnauthorizedAccessException();

        var result = new EntityNoteDeleteResult(
            note.Id, note.EntityId, note.Visibility.ToString(), note.AuthorId);

        db.EntityNotes.Remove(note);
        await db.SaveChangesAsync();
        return result;
    }
}
