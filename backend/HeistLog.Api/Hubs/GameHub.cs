// backend/HeistLog.Api/Hubs/GameHub.cs
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Api.Hubs;

// [Authorize] removed — hub now accepts anonymous connections.
// JoinGame guards against null UserIdentifier; JoinGameAsObserver validates the token.
public class GameHub(AppDbContext db, IObserverLinkService observerLinkService) : Hub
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

    public async Task JoinGameAsObserver(Guid gameId, Guid token)
    {
        var isValid = await observerLinkService.ValidateObserverTokenAsync(token, gameId);
        if (!isValid) return; // silently ignore invalid tokens

        await Groups.AddToGroupAsync(Context.ConnectionId, $"game:{gameId}:observers");
    }
}
