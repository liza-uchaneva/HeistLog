namespace HeistLog.Application.DTOs;

public record ClockDto(
    Guid Id,
    Guid GameId,
    string Name,
    int SegmentCount,
    int CurrentValue,
    bool IsVisibleToPlayers,
    bool IsTemporary,
    DateTimeOffset CreatedAt);
