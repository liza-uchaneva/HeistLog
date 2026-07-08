using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

/// <summary>
/// Base controller that provides shared SignalR group name helpers and the
/// current user's ID for all game-scoped controllers.
/// </summary>
public abstract class GameHubControllerBase : ControllerBase
{
    protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    protected static string GmGroup(Guid gameId) => $"game:{gameId}:gm";
    protected static string PlayersGroup(Guid gameId) => $"game:{gameId}:players";
    protected static string ObserversGroup(Guid gameId) => $"game:{gameId}:observers";
}
