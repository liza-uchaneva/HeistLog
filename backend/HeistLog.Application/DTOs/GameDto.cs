namespace HeistLog.Application.DTOs;

// Role is the current user's role in this game ("GM" or "Player")
public record GameDto(Guid Id, string Name, string? Description, DateTimeOffset CreatedAt, string Role);
