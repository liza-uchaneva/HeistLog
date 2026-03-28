using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Api.Hubs;

[Authorize]
public class GameHub(AppDbContext db) : Hub
{
    /// <summary>
    /// Called by the client after connecting.
    /// Adds the caller to the appropriate SignalR group for the game:
    ///   game:{gameId}:gm     — GM only
    ///   game:{gameId}:players — Players
    /// Non-participants are silently ignored (no group joined).
    /// </summary>
    public async Task JoinGame(Guid gameId)
    {
        var userId = Context.UserIdentifier!;
        var participant = await db.GameParticipants
            .FirstOrDefaultAsync(p => p.GameId == gameId && p.UserId == userId);

        if (participant == null) return;

        var group = participant.Role == GameRole.GM
            ? $"game:{gameId}:gm"
            : $"game:{gameId}:players";

        await Groups.AddToGroupAsync(Context.ConnectionId, group);
    }
}
