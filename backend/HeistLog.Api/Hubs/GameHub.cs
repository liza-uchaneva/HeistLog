// backend/HeistLog.Api/Hubs/GameHub.cs
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Api.Hubs;

// JoinGame ignores anonymous connections and non-participants.
public class GameHub(AppDbContext db) : Hub
{
    public async Task JoinGame(Guid gameId)
    {
        var userId = Context.UserIdentifier;
        if (userId == null) return; // anonymous connection — silently ignore

        var participant = await db.GameParticipants
            .FirstOrDefaultAsync(p => p.GameId == gameId && p.UserId == userId);

        if (participant == null) return;

        var group = participant.Role == GameRole.GM
            ? $"game:{gameId}:gm"
            : $"game:{gameId}:players";

        await Groups.AddToGroupAsync(Context.ConnectionId, group);
    }
}
