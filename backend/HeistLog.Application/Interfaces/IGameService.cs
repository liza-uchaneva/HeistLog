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

    /// <summary>
    /// Returns game detail with all participants for a caller who is in the game.
    /// Returns null if the game does not exist or the caller is not a participant.
    /// </summary>
    Task<GameDetailDto?> GetGameAsync(string userId, Guid gameId);

    /// <summary>
    /// Updates game name and description. Throws UnauthorizedAccessException if caller is not GM.
    /// Returns the updated game detail.
    /// </summary>
    Task<GameDetailDto> UpdateGameAsync(string userId, Guid gameId, string name, string? description);

    /// <summary>
    /// Hard-deletes the game and all its data via cascade.
    /// Throws UnauthorizedAccessException if caller is not GM.
    /// Throws KeyNotFoundException if game does not exist.
    /// </summary>
    Task DeleteGameAsync(string userId, Guid gameId);

    /// <summary>
    /// Removes a participant from the game. Caller must be GM.
    /// Throws UnauthorizedAccessException if caller is not GM.
    /// Throws InvalidOperationException if targetUserId equals callerId (cannot kick self).
    /// Throws KeyNotFoundException if target is not a participant.
    /// </summary>
    Task RemoveParticipantAsync(string userId, Guid gameId, string targetUserId);

    /// <summary>
    /// Removes the caller from the game. Caller must be a non-GM participant.
    /// Throws InvalidOperationException if caller is GM.
    /// Throws KeyNotFoundException if caller is not a participant.
    /// </summary>
    Task LeaveGameAsync(string userId, Guid gameId);
}
