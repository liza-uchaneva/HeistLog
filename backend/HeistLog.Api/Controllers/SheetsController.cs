using System.Text.Json;
using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HeistLog.Api.Controllers;

public record CreateSheetRequest(
    Guid TemplateId, string OwnerType, string? OwnerId,
    IReadOnlyList<SheetValueDto>? InitialValues = null, bool? PlayersCanEdit = null);
public record SheetSettingsRequest(bool PlayersCanEdit);
public record PatchFieldRequest(string FieldPath, JsonElement? Value);
public record CreateCharacterRequest(Guid TemplateId);

[ApiController]
[Route("api/games/{gameId:guid}/sheets")]
[Authorize]
public class SheetsController(ISheetService sheets, IHubContext<GameHub> hub) : GameHubControllerBase
{
    private Task BroadcastAll(Guid gameId, string evt, object payload) =>
        Task.WhenAll(
            hub.Clients.Group(GmGroup(gameId)).SendAsync(evt, payload),
            hub.Clients.Group(PlayersGroup(gameId)).SendAsync(evt, payload),
            hub.Clients.Group(ObserversGroup(gameId)).SendAsync(evt, payload));

    // Party scope — GM + players only, never observers (used for character sheets).
    private Task BroadcastParty(Guid gameId, string evt, object payload) =>
        Task.WhenAll(
            hub.Clients.Group(GmGroup(gameId)).SendAsync(evt, payload),
            hub.Clients.Group(PlayersGroup(gameId)).SendAsync(evt, payload));

    // Crew sheets broadcast to everyone (incl. observers); character sheets stay party-only.
    private Task BroadcastSheet(Guid gameId, string ownerType, string evt, object payload) =>
        ownerType == "crew" ? BroadcastAll(gameId, evt, payload) : BroadcastParty(gameId, evt, payload);

    [HttpPost("/api/games/{gameId:guid}/characters")]
    public async Task<IActionResult> CreateCharacter(Guid gameId, [FromBody] CreateCharacterRequest req)
    {
        try
        {
            var dto = await sheets.CreateCharacterAsync(gameId, UserId, req.TemplateId);
            await BroadcastParty(gameId, "SheetInstanceCreated",
                new { instanceId = dto.Id, templateName = dto.TemplateName, ownerType = dto.OwnerType, ownerId = dto.OwnerId });
            return CreatedAtAction(nameof(Get), new { gameId, id = dto.Id }, dto);
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid gameId, [FromBody] CreateSheetRequest req)
    {
        var ownerType = req.OwnerType is "crew" or "character" ? req.OwnerType : null;
        if (ownerType is null) return BadRequest("ownerType must be 'crew' or 'character'.");
        try
        {
            var dto = await sheets.CreateInstanceAsync(
                gameId, UserId, req.TemplateId, ownerType, req.OwnerId, req.InitialValues, req.PlayersCanEdit);
            await BroadcastSheet(gameId, dto.OwnerType, "SheetInstanceCreated",
                new { instanceId = dto.Id, templateName = dto.TemplateName, ownerType = dto.OwnerType, ownerId = dto.OwnerId });
            return CreatedAtAction(nameof(Get), new { gameId, id = dto.Id }, dto);
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid gameId)
    {
        try { return Ok(await sheets.ListInstancesAsync(gameId, UserId)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid gameId, Guid id)
    {
        try { return Ok(await sheets.GetInstanceAsync(gameId, id, UserId)); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid gameId, Guid id)
    {
        try
        {
            var ownerType = await sheets.DeleteInstanceAsync(gameId, id, UserId);
            await BroadcastSheet(gameId, ownerType, "SheetInstanceDeleted", new { instanceId = id });
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{id:guid}/settings")]
    public async Task<IActionResult> PatchSettings(Guid gameId, Guid id, [FromBody] SheetSettingsRequest req)
    {
        try
        {
            var value = await sheets.SetPlayersCanEditAsync(gameId, id, UserId, req.PlayersCanEdit);
            await BroadcastSheet(gameId, await sheets.GetOwnerTypeAsync(gameId, id), "SheetSettingsUpdated", new { instanceId = id, playersCanEdit = value });
            return Ok(new { playersCanEdit = value });
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<IActionResult> AddNote(Guid gameId, Guid id, [FromBody] CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content)) return BadRequest("Content is required.");
        try
        {
            var note = await sheets.AddNoteAsync(gameId, id, UserId, request.Content, request.Visibility);
            if (note.Visibility == "Public")
                await BroadcastSheet(gameId, await sheets.GetOwnerTypeAsync(gameId, id), "SheetNoteAdded", new { instanceId = id, note });
            else // Personal — only the author sees it
                await hub.Clients.User(note.AuthorId).SendAsync("SheetNoteAdded", new { instanceId = id, note });
            return CreatedAtAction(nameof(AddNote), new { gameId, id }, note);
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}/notes/{noteId:guid}")]
    public async Task<IActionResult> DeleteNote(Guid gameId, Guid id, Guid noteId)
    {
        try
        {
            var result = await sheets.DeleteNoteAsync(gameId, id, noteId, UserId);
            if (result.Visibility == "Public")
                await BroadcastSheet(gameId, await sheets.GetOwnerTypeAsync(gameId, id), "SheetNoteRemoved", new { instanceId = id, noteId });
            else // Personal
                await hub.Clients.User(result.AuthorId).SendAsync("SheetNoteRemoved", new { instanceId = id, noteId });
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{id:guid}/fields")]
    public async Task<IActionResult> PatchField(Guid gameId, Guid id, [FromBody] PatchFieldRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.FieldPath)) return BadRequest("fieldPath is required.");
        try
        {
            var (instanceId, ownerType, fieldPath, value) = await sheets.PatchFieldAsync(gameId, id, UserId, req.FieldPath, req.Value);
            object? outValue = value is null ? null : JsonSerializer.Deserialize<object>(value.Value.GetRawText());
            await BroadcastSheet(gameId, ownerType, "SheetFieldUpdated",
                new { instanceId, fieldPath, value = outValue, updatedByUserId = UserId });
            return Ok(new { fieldPath, value = outValue });
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
