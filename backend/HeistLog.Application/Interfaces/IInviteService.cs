using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IInviteService
{
    /// <summary>
    /// GM generates a single-use invite token for their game.
    /// Throws UnauthorizedAccessException if gmUserId is not GM of the game.
    /// </summary>
    Task<PlayerInviteDto> GenerateInviteAsync(string gmUserId, Guid gameId, TimeSpan? expiry = null);

    /// <summary>
    /// Consumes an invite token, creating a Player participant row.
    /// Throws KeyNotFoundException if token is unknown.
    /// Throws InvalidOperationException if token is used, expired, or user is already a participant.
    /// </summary>
    Task<GameDto> ConsumeInviteAsync(string userId, Guid token);
}
