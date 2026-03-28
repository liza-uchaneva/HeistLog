namespace HeistLog.Application.DTOs;

public record GameDetailDto(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    string MyRole,
    IReadOnlyList<ParticipantDto> Participants,
    IReadOnlyList<ClockDto> Clocks);
