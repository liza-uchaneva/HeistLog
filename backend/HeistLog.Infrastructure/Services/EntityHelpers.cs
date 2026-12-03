using HeistLog.Application.Interfaces;
using HeistLog.Application.DTOs;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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

    // The URL a picture is loaded from (null when there is none).
    public static string? ImageUrl(IImageStore store, string? imagePath) =>
        imagePath == null ? null : store.PublicUrl(imagePath);

    public static string? ImageUrl(IImageStore store, GameEntity e) => ImageUrl(store, e.ImagePath);

    public static string ContentTypeFor(string extension) => extension.ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".gif" => "image/gif",
        _ => "image/jpeg",
    };

    // Stores the picture under a fresh key (uploads/<gameId>/<entityId>-<8 hex><ext>, so a changed
    // picture is never served stale from a cache), saves the new path, then removes the old object.
    public static async Task WriteImageAsync(
        AppDbContext db, IImageStore store, ILogger log, GameEntity entity, Stream imageStream, string extension)
    {
        var key = $"uploads/{entity.GameId}/{entity.Id}-{Guid.NewGuid().ToString("N")[..8]}{extension}";
        await store.SaveAsync(key, imageStream, ContentTypeFor(extension));

        var oldKey = entity.ImagePath;
        entity.ImagePath = key;
        await db.SaveChangesAsync();

        if (oldKey != null && oldKey != key) await DeleteImageQuietlyAsync(store, log, oldKey);
    }

    // Removing a picture after the database already changed must never fail the request.
    public static async Task DeleteImageQuietlyAsync(IImageStore store, ILogger log, string key)
    {
        try { await store.DeleteAsync(key); }
        catch (Exception ex) { log.LogWarning(ex, "Could not delete picture {Key} from storage", key); }
    }
}
