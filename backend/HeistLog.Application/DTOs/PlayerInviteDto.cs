namespace HeistLog.Application.DTOs;

public record PlayerInviteDto(
    Guid Id,
    Guid GameId,
    Guid Token,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    bool IsUsed);
