using HeistLog.Api.Hubs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

public record CreatePlaceRequest([MaxLength(200)] string Name, string? Description);
public record UpdatePlaceRequest([MaxLength(200)] string Name, string? Description);

[ApiController]
[Route("api/games/{gameId:guid}/places")]
[Authorize]
public class PlacesController(IEntityService entityService, IHubContext<GameHub> hub) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private static string GmGroup(Guid gameId) => $"game:{gameId}:gm";
    private static string PlayersGroup(Guid gameId) => $"game:{gameId}:players";
    private static string ObserversGroup(Guid gameId) => $"game:{gameId}:observers";

    [HttpGet]
    public async Task<IActionResult> GetPlaces(Guid gameId)
    {
        try
        {
            var places = await entityService.GetPlacesAsync(gameId, UserId);
            return Ok(places);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid gameId, [FromBody] CreatePlaceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        try
        {
            var dto = await entityService.CreatePlaceAsync(gameId, UserId, request.Name, request.Description);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceAdded", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceAdded", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceAdded", dto);
            }
            return CreatedAtAction(nameof(Create), new { gameId }, dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid gameId, Guid id, [FromBody] UpdatePlaceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        try
        {
            var dto = await entityService.UpdatePlaceAsync(gameId, id, UserId, request.Name, request.Description);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceUpdated", dto);
            }
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid gameId, Guid id)
    {
        try
        {
            var wasVisible = await entityService.DeleteEntityAsync(gameId, id, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceRemoved", id);
            if (wasVisible)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceRemoved", id);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceRemoved", id);
            }
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{id:guid}/visibility")]
    public async Task<IActionResult> ToggleVisibility(
        Guid gameId, Guid id, [FromBody] ToggleVisibilityRequest request)
    {
        try
        {
            var result = await entityService.TogglePlaceVisibilityAsync(gameId, id, UserId, request.IsHiddenFromPlayers);
            var dto = result.Place;

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", dto);

            if (!dto.IsHiddenFromPlayers && result.WasHidden)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceAdded", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceAdded", dto);
            }
            else if (dto.IsHiddenFromPlayers && !result.WasHidden)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceRemoved", id);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceRemoved", id);
            }

            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/image")]
    public async Task<IActionResult> UploadImage(Guid gameId, Guid id, IFormFile image)
    {
        if (image == null || image.Length == 0)
            return BadRequest("Image file is required.");
        var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (ext is not (".jpg" or ".jpeg" or ".png" or ".gif" or ".webp"))
            return BadRequest("Unsupported image format.");
        try
        {
            using var stream = image.OpenReadStream();
            var dto = await entityService.UploadPlaceImageAsync(gameId, id, UserId, stream, ext);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceUpdated", dto);
            }
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}/image")]
    public async Task<IActionResult> DeleteImage(Guid gameId, Guid id)
    {
        try
        {
            var dto = await entityService.DeletePlaceImageAsync(gameId, id, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceUpdated", dto);
            }
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<IActionResult> AddNote(Guid gameId, Guid id, [FromBody] CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest("Content is required.");
        var validVisibilities = new[] { "Public", "GmOnly", "Personal" };
        if (!validVisibilities.Contains(request.Visibility, StringComparer.OrdinalIgnoreCase))
            return BadRequest("Visibility must be Public, GmOnly, or Personal.");
        try
        {
            var note = await entityService.AddNoteAsync(gameId, id, UserId, request.Content, request.Visibility);
            if (note.Visibility == "Public")
            {
                await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceNoteAdded", id, note);
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceNoteAdded", id, note);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceNoteAdded", id, note);
            }
            else if (note.Visibility == "GmOnly")
            {
                await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceNoteAdded", id, note);
            }
            else
            {
                await hub.Clients.User(note.AuthorId).SendAsync("PlaceNoteAdded", id, note);
            }
            return CreatedAtAction(nameof(AddNote), new { gameId, id }, note);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}/notes/{noteId:guid}")]
    public async Task<IActionResult> DeleteNote(Guid gameId, Guid id, Guid noteId)
    {
        try
        {
            var result = await entityService.DeleteNoteAsync(gameId, id, noteId, UserId);
            if (result.Visibility == "Public")
            {
                await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceNoteRemoved", id, noteId);
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceNoteRemoved", id, noteId);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceNoteRemoved", id, noteId);
            }
            else if (result.Visibility == "GmOnly")
            {
                await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceNoteRemoved", id, noteId);
            }
            else
            {
                await hub.Clients.User(result.AuthorId).SendAsync("PlaceNoteRemoved", id, noteId);
            }
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/clocks/{clockId:guid}")]
    public async Task<IActionResult> LinkClock(Guid gameId, Guid id, Guid clockId)
    {
        try
        {
            var result = await entityService.LinkClockToPlaceAsync(gameId, id, clockId, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", result.GmView);
            if (!result.GmView.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceUpdated", result.PlayerView);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceUpdated", result.PlayerView);
            }
            return Ok(result.GmView);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{id:guid}/clocks/{clockId:guid}")]
    public async Task<IActionResult> UnlinkClock(Guid gameId, Guid id, Guid clockId)
    {
        try
        {
            var result = await entityService.UnlinkClockFromPlaceAsync(gameId, id, clockId, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PlaceUpdated", result.GmView);
            if (!result.GmView.IsHiddenFromPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PlaceUpdated", result.PlayerView);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("PlaceUpdated", result.PlayerView);
            }
            return Ok(result.GmView);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
