using HeistLog.Application.DTOs;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

// Shared by EntityService (people, places) and FactionService.
internal static class EntityHelpers
{
    public static async Task<(bool isParticipant, bool isGm)> GetRoleAsync(AppDbContext db, Guid gameId, string userId)
    {
        var participant = await db.GameParticipants
            .FirstOrDefaultAsync(p => p.GameId == gameId && p.UserId == userId);
        if (participant == null) return (false, false);
        return (true, participant.Role == GameRole.GM);
    }

    public static IReadOnlyList<EntityNoteDto> FilterNotes(IEnumerable<EntityNote> notes, string userId)
        => notes
            .Where(n =>
                n.Visibility == NoteVisibility.Public ||
                (n.Visibility == NoteVisibility.Personal && n.AuthorId == userId))
            .OrderBy(n => n.CreatedAt)
            .Select(n => new EntityNoteDto(
                n.Id, n.Content, n.Visibility.ToString(),
                n.AuthorId, n.Author.DisplayName, n.CreatedAt))
            .ToList()
            .AsReadOnly();

    public static IReadOnlyList<LinkedClockDto> MapClocks(IEnumerable<EntityClockLink> links, bool isGm)
        => links
            .Where(l => isGm || l.Clock.IsVisibleToPlayers)
            .Select(l => new LinkedClockDto(
                l.Clock.Id, l.Clock.Name, l.Clock.CurrentValue, l.Clock.SegmentCount, l.Clock.IsTemporary))
            .ToList()
            .AsReadOnly();

    // The one player filter for link lists. Needs self.OutgoingLinks (with To) and
    // self.IncomingLinks (with From) loaded. A non-GM never sees a hidden link or a link whose
    // other end is hidden. Oldest first.
    public static IReadOnlyList<EntityLinkDto> MapLinks(GameEntity self, bool isGm)
    {
        var outgoing = self.OutgoingLinks.Select(l => (Link: l, Other: l.To, Direction: "out"));
        var incoming = self.IncomingLinks.Select(l => (Link: l, Other: l.From, Direction: "in"));
        return outgoing.Concat(incoming)
            .Where(x => isGm || (!x.Link.IsHiddenFromPlayers && !x.Other.IsHiddenFromPlayers && !self.IsHiddenFromPlayers))
            .OrderBy(x => x.Link.CreatedAt).ThenBy(x => x.Link.Id)
            .Select(x => new EntityLinkDto(
                x.Link.Id, x.Other.Id, x.Other is Person ? "person" : "faction", x.Other.Name,
                x.Other.IsHiddenFromPlayers, x.Direction, x.Link.Label, x.Link.Color,
                x.Link.IsMutual, x.Link.IsHiddenFromPlayers))
            .ToList();
    }

    public static string? ImageUrl(GameEntity e) => e.ImagePath != null ? $"/{e.ImagePath}" : null;

    // Writes uploads/<gameId>/<entityId><ext>, saves the new path, then removes an old file
    // with a different extension. The file is written before the DB changes.
    public static async Task WriteImageAsync(
        AppDbContext db, string contentRoot, GameEntity entity, Stream imageStream, string extension)
    {
        var uploadsDir = Path.Combine(contentRoot, "uploads", entity.GameId.ToString());
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{entity.Id}{extension}";
        var oldImagePath = entity.ImagePath;

        await using (var fs = File.Create(Path.Combine(uploadsDir, fileName)))
            await imageStream.CopyToAsync(fs);

        entity.ImagePath = $"uploads/{entity.GameId}/{fileName}";
        await db.SaveChangesAsync();

        if (oldImagePath != null && oldImagePath != entity.ImagePath)
            DeleteImageFile(contentRoot, oldImagePath);
    }

    public static void DeleteImageFile(string contentRoot, string imagePath)
    {
        var file = Path.Combine(contentRoot, imagePath);
        if (File.Exists(file)) File.Delete(file);
    }
}
