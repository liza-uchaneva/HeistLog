using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HeistLog.Api.Controllers;

// Links between people and factions (GM only). Changes send the payload-less FactionsChanged,
// which makes clients refetch factions, people and the map; players hear it only when the
// link was visible to them before or after the change.
[ApiController]
[Route("api/games/{gameId:guid}/links")]
[Authorize]
public class LinksController(IEntityLinkService links, IHubContext<GameHub> hub) : GameHubControllerBase
{
    private Task NotifyAsync(Guid gameId, bool notifyPlayers) =>
        notifyPlayers
            ? Task.WhenAll(
                hub.Clients.Group(GmGroup(gameId)).SendAsync("FactionsChanged"),
                hub.Clients.Group(PlayersGroup(gameId)).SendAsync("FactionsChanged"))
            : hub.Clients.Group(GmGroup(gameId)).SendAsync("FactionsChanged");

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpPost]
    public Task<IActionResult> Create(Guid gameId, [FromBody] EntityLinkInput request) =>
        Run(async () =>
        {
            var result = await links.CreateAsync(gameId, UserId, request);
            await NotifyAsync(gameId, result.NotifyPlayers);
            return Ok(new EntityLinkCreated(result.LinkId));
        });

    [HttpPut("{linkId:guid}")]
    public Task<IActionResult> Update(Guid gameId, Guid linkId, [FromBody] EntityLinkInput request) =>
        Run(async () =>
        {
            var result = await links.UpdateAsync(gameId, linkId, UserId, request);
            await NotifyAsync(gameId, result.NotifyPlayers);
            return NoContent();
        });

    [HttpDelete("{linkId:guid}")]
    public Task<IActionResult> Delete(Guid gameId, Guid linkId) =>
        Run(async () =>
        {
            var result = await links.DeleteAsync(gameId, linkId, UserId);
            await NotifyAsync(gameId, result.NotifyPlayers);
            return NoContent();
        });
}
