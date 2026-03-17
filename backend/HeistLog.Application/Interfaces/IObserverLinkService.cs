using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IObserverLinkService
{
    /// <summary>
    /// GM generates a new observer link, revoking any previously active link for the game.
    /// Throws UnauthorizedAccessException if gmUserId is not GM of the game.
    /// </summary>
    Task<ObserverLinkDto> GenerateObserverLinkAsync(string gmUserId, Guid gameId);

    /// <summary>
    /// Revokes all active observer links for the game.
    /// Throws UnauthorizedAccessException if gmUserId is not GM of the game.
    /// </summary>
    Task RevokeObserverLinkAsync(string gmUserId, Guid gameId);

    /// <summary>Returns true if the token is active (not revoked) for the given game.</summary>
    Task<bool> ValidateObserverTokenAsync(Guid token, Guid gameId);
}
