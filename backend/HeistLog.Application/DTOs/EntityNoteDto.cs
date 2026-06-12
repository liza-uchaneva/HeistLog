namespace HeistLog.Application.DTOs;

public record EntityNoteDto(
    Guid Id,
    string Content,
    string Visibility,   // "Public" | "GmOnly" | "Personal"
    string AuthorId,
    string AuthorDisplayName,
    DateTimeOffset CreatedAt);

public record EntityNoteDeleteResult(Guid NoteId, Guid EntityId, string Visibility, string AuthorId);
