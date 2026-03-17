using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IGameService
{
    /// <summary>Creates a game and assigns the creator as GM.</summary>
    Task<GameDto> CreateGameAsync(string userId, string name, string? description);

    /// <summary>Returns all games where userId is GM or Player, with role per entry.</summary>
    Task<IReadOnlyList<GameDto>> GetGamesForUserAsync(string userId);

    /// <summary>Returns true if userId has Role = GM for the given game.</summary>
    Task<bool> IsGmAsync(string userId, Guid gameId);

    /// <summary>Returns true if userId has any participant row for the given game.</summary>
    Task<bool> IsParticipantAsync(string userId, Guid gameId);
}
