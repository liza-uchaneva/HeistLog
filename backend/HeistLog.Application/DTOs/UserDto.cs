namespace HeistLog.Application.DTOs;

public record UserDto(
    string Id,
    string DisplayName,
    string Email,
    IReadOnlyList<string> LinkedProviders);
