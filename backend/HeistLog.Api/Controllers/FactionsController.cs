using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;

namespace HeistLog.Api.Controllers;

public record FactionRequest([MaxLength(200)] string Name, string? Description);
public record StatusValueRequest(int Value);
public record FactionTemplateRequest(Guid TemplateId);
public record MapPositionRequest(string NodeId, double X, double Y);

[ApiController]
[Route("api/games/{gameId:guid}/factions")]
[Authorize]
public class FactionsController(IFactionService factions, IHubContext<GameHub> hub) : GameHubControllerBase
{
    // One payload-less event; clients refetch what they show. Hidden-only changes reach the GM only.
    private Task NotifyFactionsChangedAsync(Guid gameId, bool notifyPlayers) =>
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

    private async Task<IActionResult> Changed(Guid gameId, FactionResult result)
    {
        await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
        return Ok(result.Faction);
    }

    [HttpGet]
    public Task<IActionResult> List(Guid gameId) =>
        Run(async () => Ok(await factions.ListAsync(gameId, UserId)));

    [HttpGet("graph")]
    public Task<IActionResult> Graph(Guid gameId) =>
        Run(async () => Ok(await factions.GetGraphAsync(gameId, UserId)));

    [HttpPut("map-position")]
    public Task<IActionResult> SetMapPosition(Guid gameId, [FromBody] MapPositionRequest request) =>
        Run(async () =>
        {
            var change = await factions.SetMapPositionAsync(gameId, UserId, request.NodeId ?? "", request.X, request.Y);
            await NotifyFactionsChangedAsync(gameId, change.NotifyPlayers);
            return NoContent();
        });

    [HttpGet("template")]
    public Task<IActionResult> GetTemplate(Guid gameId) =>
        Run(async () => await factions.GetTemplateAsync(gameId, UserId) is { } t ? Ok(t) : NoContent());

    [HttpPut("template")]
    public Task<IActionResult> SetTemplate(Guid gameId, [FromBody] FactionTemplateRequest request) =>
        Run(async () =>
        {
            await factions.SetTemplateAsync(gameId, UserId, request.TemplateId);
            await NotifyFactionsChangedAsync(gameId, notifyPlayers: true);
            return Ok(await factions.GetTemplateAsync(gameId, UserId));
        });

    [HttpGet("{id:guid}")]
    public Task<IActionResult> Get(Guid gameId, Guid id) =>
        Run(async () => Ok(await factions.GetAsync(gameId, id, UserId)));

    [HttpPost]
    public Task<IActionResult> Create(Guid gameId, [FromBody] FactionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Task.FromResult<IActionResult>(BadRequest("Name is required."));
        return Run(async () =>
        {
            var result = await factions.CreateAsync(gameId, UserId, request.Name, request.Description);
            await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return CreatedAtAction(nameof(Get), new { gameId, id = result.Faction.Id }, result.Faction);
        });
    }

    [HttpPatch("{id:guid}")]
    public Task<IActionResult> Update(Guid gameId, Guid id, [FromBody] FactionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Task.FromResult<IActionResult>(BadRequest("Name is required."));
        return Run(async () => await Changed(gameId,
            await factions.UpdateAsync(gameId, id, UserId, request.Name, request.Description)));
    }

    [HttpPatch("{id:guid}/visibility")]
    public Task<IActionResult> SetVisibility(Guid gameId, Guid id, [FromBody] ToggleVisibilityRequest request) =>
        Run(async () => await Changed(gameId,
            await factions.SetHiddenAsync(gameId, id, UserId, request.IsHiddenFromPlayers)));

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Delete(Guid gameId, Guid id) =>
        Run(async () =>
        {
            var change = await factions.DeleteAsync(gameId, id, UserId);
            await NotifyFactionsChangedAsync(gameId, change.NotifyPlayers);
            return NoContent();
        });

    [HttpPost("{id:guid}/image")]
    [RequestSizeLimit(ImageUploadRules.RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImageUploadRules.RequestLimitBytes)]
    public Task<IActionResult> UploadImage(Guid gameId, Guid id, IFormFile image)
    {
        if (ImageUploadRules.Validate(image, out var ext) is { } error)
            return Task.FromResult<IActionResult>(BadRequest(error));
        return Run(async () =>
        {
            using var stream = image.OpenReadStream();
            return await Changed(gameId, await factions.UploadImageAsync(gameId, id, UserId, stream, ext));
        });
    }

    [HttpDelete("{id:guid}/image")]
    public Task<IActionResult> DeleteImage(Guid gameId, Guid id) =>
        Run(async () => await Changed(gameId, await factions.DeleteImageAsync(gameId, id, UserId)));

    [HttpPost("{id:guid}/clocks/{clockId:guid}")]
    public Task<IActionResult> LinkClock(Guid gameId, Guid id, Guid clockId) =>
        Run(async () => await Changed(gameId, await factions.LinkClockAsync(gameId, id, clockId, UserId)));

    [HttpDelete("{id:guid}/clocks/{clockId:guid}")]
    public Task<IActionResult> UnlinkClock(Guid gameId, Guid id, Guid clockId) =>
        Run(async () => await Changed(gameId, await factions.UnlinkClockAsync(gameId, id, clockId, UserId)));

    [HttpPut("{id:guid}/crew-status")]
    public Task<IActionResult> SetCrewStatus(Guid gameId, Guid id, [FromBody] StatusValueRequest request) =>
        Run(async () => await Changed(gameId, await factions.SetCrewStatusAsync(gameId, id, UserId, request.Value)));

    [HttpPost("links")]
    public Task<IActionResult> CreateLink(Guid gameId, [FromBody] FactionLinkInput request) =>
        Run(async () =>
        {
            var result = await factions.CreateLinkAsync(gameId, UserId, request);
            await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return Ok(new FactionLinkCreated(result.LinkId));
        });

    [HttpPut("links/{linkId:guid}")]
    public Task<IActionResult> UpdateLink(Guid gameId, Guid linkId, [FromBody] FactionLinkInput request) =>
        Run(async () =>
        {
            var result = await factions.UpdateLinkAsync(gameId, linkId, UserId, request);
            await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return NoContent();
        });

    [HttpDelete("links/{linkId:guid}")]
    public Task<IActionResult> DeleteLink(Guid gameId, Guid linkId) =>
        Run(async () =>
        {
            var result = await factions.DeleteLinkAsync(gameId, linkId, UserId);
            await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return NoContent();
        });

    [HttpPost("{id:guid}/members/{personId:guid}")]
    public Task<IActionResult> AddMember(Guid gameId, Guid id, Guid personId) =>
        Run(async () => await Changed(gameId, await factions.AddMemberAsync(gameId, id, personId, UserId)));

    [HttpDelete("{id:guid}/members/{personId:guid}")]
    public Task<IActionResult> RemoveMember(Guid gameId, Guid id, Guid personId) =>
        Run(async () => await Changed(gameId, await factions.RemoveMemberAsync(gameId, id, personId, UserId)));

    [HttpPut("{id:guid}/members/{personId:guid}/visibility")]
    public Task<IActionResult> SetMemberVisibility(Guid gameId, Guid id, Guid personId, [FromBody] ToggleVisibilityRequest request) =>
        Run(async () => await Changed(gameId, await factions.SetMemberHiddenAsync(gameId, id, personId, UserId, request.IsHiddenFromPlayers)));

    [HttpPost("{id:guid}/notes")]
    public Task<IActionResult> AddNote(Guid gameId, Guid id, [FromBody] CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return Task.FromResult<IActionResult>(BadRequest("Content is required."));
        if (!Enum.TryParse<NoteVisibility>(request.Visibility, ignoreCase: true, out _))
            return Task.FromResult<IActionResult>(BadRequest("Visibility must be Public or Personal."));
        return Run(async () =>
        {
            var result = await factions.AddNoteAsync(gameId, id, UserId, request.Content, request.Visibility);
            if (result.Note.Visibility == "Personal")
                await hub.Clients.User(result.Note.AuthorId).SendAsync("FactionsChanged");
            else
                await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return CreatedAtAction(nameof(Get), new { gameId, id }, result.Note);
        });
    }

    [HttpDelete("{id:guid}/notes/{noteId:guid}")]
    public Task<IActionResult> DeleteNote(Guid gameId, Guid id, Guid noteId) =>
        Run(async () =>
        {
            var result = await factions.DeleteNoteAsync(gameId, id, noteId, UserId);
            if (result.Deleted.Visibility == "Personal")
                await hub.Clients.User(result.Deleted.AuthorId).SendAsync("FactionsChanged");
            else
                await NotifyFactionsChangedAsync(gameId, result.NotifyPlayers);
            return NoContent();
        });
}
