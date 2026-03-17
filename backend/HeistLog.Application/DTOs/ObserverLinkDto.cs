namespace HeistLog.Application.DTOs;

public record ObserverLinkDto(
    Guid Id,
    Guid GameId,
    Guid Token,
    DateTimeOffset CreatedAt,
    bool IsRevoked);
