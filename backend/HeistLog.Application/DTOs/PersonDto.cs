namespace HeistLog.Application.DTOs;

public record PersonDto(
    Guid Id,
    string Name,
    string? Description,
    string? ImageUrl,
    bool IsHiddenFromPlayers,
    IReadOnlyList<EntityNoteDto> Notes,
    IReadOnlyList<LinkedClockDto> LinkedClocks,
    IReadOnlyList<FactionBadgeDto> Factions);

public record PersonVisibilityResult(PersonDto Person, bool WasHidden);
