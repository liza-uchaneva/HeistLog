using HeistLog.Api.Hubs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HeistLog.Api.Controllers;

public record AddPlaybookRequest(Guid TemplateId);

[ApiController]
[Route("api/games/{gameId:guid}/playbooks")]
[Authorize]
public class PlaybooksController(IPlaybookService playbooks, IHubContext<GameHub> hub) : GameHubControllerBase
{
    // Party scope — GM + players only, never observers.
    private Task BroadcastParty(Guid gameId, string evt, object payload) =>
        Task.WhenAll(
            hub.Clients.Group(GmGroup(gameId)).SendAsync(evt, payload),
            hub.Clients.Group(PlayersGroup(gameId)).SendAsync(evt, payload));

    [HttpGet]
    public async Task<IActionResult> List(Guid gameId)
    {
        try { return Ok(await playbooks.ListAsync(gameId, UserId)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Add(Guid gameId, [FromBody] AddPlaybookRequest req)
    {
        try
        {
            var dto = await playbooks.AddAsync(gameId, UserId, req.TemplateId);
            await BroadcastParty(gameId, "PlaybookAdded", new { gameId, playbook = dto });
            return Ok(dto);
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Remove(Guid gameId, Guid id)
    {
        try
        {
            await playbooks.RemoveAsync(gameId, UserId, id);
            await BroadcastParty(gameId, "PlaybookRemoved", new { gameId, playbookId = id });
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
