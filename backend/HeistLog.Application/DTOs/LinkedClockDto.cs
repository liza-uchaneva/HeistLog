namespace HeistLog.Application.DTOs;

public record LinkedClockDto(Guid Id, string Name, int CurrentValue, int SegmentCount, bool IsTemporary);
