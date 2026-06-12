namespace HeistLog.Application.DTOs;

public record PlaceDto(
    Guid Id,
    string Name,
    string? Description,
    string? ImageUrl,
    bool IsHiddenFromPlayers,
    IReadOnlyList<EntityNoteDto> Notes,
    IReadOnlyList<LinkedClockDto> LinkedClocks);

public record PlaceVisibilityResult(PlaceDto Place, bool WasHidden);
