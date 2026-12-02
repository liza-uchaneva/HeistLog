using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;

namespace HeistLog.Api.Controllers;

public record CreatePersonRequest([MaxLength(200)] string Name, string? Description);
public record UpdatePersonRequest([MaxLength(200)] string Name, string? Description);
public record CreateNoteRequest(string Content, string Visibility);
public record ToggleVisibilityRequest(bool IsHiddenFromPlayers);

[ApiController]
[Route("api/games/{gameId:guid}/people")]
[Authorize]
public class PeopleController(IEntityService entityService, IHubContext<GameHub> hub) : GameHubControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPeople(Guid gameId)
    {
        try
        {
            var people = await entityService.GetPeopleAsync(gameId, UserId);
            return Ok(people);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid gameId, [FromBody] CreatePersonRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        try
        {
            var dto = await entityService.CreatePersonAsync(gameId, UserId, request.Name, request.Description);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonAdded", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonAdded", await entityService.GetPersonPlayerViewAsync(gameId, dto.Id)));
            }
            return CreatedAtAction(nameof(Create), new { gameId }, dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    // A person's name, picture and existence also show on the relationships map, in faction member
    // lists and in other cards' links, so clients refetch those too. Players only if they can see them.
    private Task NotifyFactionsChangedAsync(Guid gameId, bool notifyPlayers) =>
        notifyPlayers
            ? Task.WhenAll(
                hub.Clients.Group(GmGroup(gameId)).SendAsync("FactionsChanged"),
                hub.Clients.Group(PlayersGroup(gameId)).SendAsync("FactionsChanged"))
            : hub.Clients.Group(GmGroup(gameId)).SendAsync("FactionsChanged");

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid gameId, Guid id, [FromBody] UpdatePersonRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        try
        {
            var dto = await entityService.UpdatePersonAsync(gameId, id, UserId, request.Name, request.Description);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonUpdated", await entityService.GetPersonPlayerViewAsync(gameId, dto.Id)));
            }
            await NotifyFactionsChangedAsync(gameId, !dto.IsHiddenFromPlayers);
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
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonRemoved", id);
            if (wasVisible)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonRemoved", id));
            }
            await NotifyFactionsChangedAsync(gameId, wasVisible);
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
            var result = await entityService.TogglePersonVisibilityAsync(gameId, id, UserId, request.IsHiddenFromPlayers);
            var dto = result.Person;

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", dto);

            if (!dto.IsHiddenFromPlayers && result.WasHidden)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonAdded", await entityService.GetPersonPlayerViewAsync(gameId, dto.Id)));
            }
            else if (dto.IsHiddenFromPlayers && !result.WasHidden)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonRemoved", id));
            }

            // Membership lists and badges depend on whether a person is hidden.
            await Task.WhenAll(
                hub.Clients.Group(GmGroup(gameId)).SendAsync("FactionsChanged"),
                hub.Clients.Group(PlayersGroup(gameId)).SendAsync("FactionsChanged"));
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/image")]
    [RequestSizeLimit(ImageUploadRules.RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImageUploadRules.RequestLimitBytes)]
    public async Task<IActionResult> UploadImage(Guid gameId, Guid id, IFormFile image)
    {
        if (ImageUploadRules.Validate(image, out var ext) is { } error)
            return BadRequest(error);
        try
        {
            using var stream = image.OpenReadStream();
            var dto = await entityService.UploadPersonImageAsync(gameId, id, UserId, stream, ext);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonUpdated", await entityService.GetPersonPlayerViewAsync(gameId, dto.Id)));
            }
            await NotifyFactionsChangedAsync(gameId, !dto.IsHiddenFromPlayers);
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
            var dto = await entityService.DeletePersonImageAsync(gameId, id, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", dto);
            if (!dto.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonUpdated", await entityService.GetPersonPlayerViewAsync(gameId, dto.Id)));
            }
            await NotifyFactionsChangedAsync(gameId, !dto.IsHiddenFromPlayers);
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPost("{id:guid}/notes")]
    public async Task<IActionResult> AddNote(
        Guid gameId, Guid id, [FromBody] CreateNoteRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest("Content is required.");
        if (!Enum.TryParse<NoteVisibility>(request.Visibility, ignoreCase: true, out _))
            return BadRequest("Visibility must be Public or Personal.");
        try
        {
            var note = await entityService.AddNoteAsync(gameId, id, UserId, request.Content, request.Visibility);

            if (note.Visibility == "Public")
            {
                await Task.WhenAll(
                    hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonNoteAdded", id, note),
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonNoteAdded", id, note));
            }
            else // Personal
            {
                await hub.Clients.User(note.AuthorId).SendAsync("PersonNoteAdded", id, note);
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
                await Task.WhenAll(
                    hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonNoteRemoved", id, noteId),
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonNoteRemoved", id, noteId));
            }
            else // Personal
            {
                await hub.Clients.User(result.AuthorId).SendAsync("PersonNoteRemoved", id, noteId);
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
            var result = await entityService.LinkClockToPersonAsync(gameId, id, clockId, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", result.GmView);
            if (!result.GmView.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonUpdated", result.PlayerView));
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
            var result = await entityService.UnlinkClockFromPersonAsync(gameId, id, clockId, UserId);
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("PersonUpdated", result.GmView);
            if (!result.GmView.IsHiddenFromPlayers)
            {
                await Task.WhenAll(
                    hub.Clients.Group(PlayersGroup(gameId)).SendAsync("PersonUpdated", result.PlayerView));
            }
            return Ok(result.GmView);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
