// backend/HeistLog.Api/Controllers/ClocksController.cs
using HeistLog.Api.Hubs;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.ComponentModel.DataAnnotations;

namespace HeistLog.Api.Controllers;

public record CreateClockRequest(
    [MaxLength(200)] string Name,
    int SegmentCount,
    [Range(0, 12)] int CurrentValue,
    bool IsVisibleToPlayers,
    bool IsTemporary);

public record UpdateClockRequest(
    [MaxLength(200)] string Name,
    int SegmentCount,
    [Range(0, 12)] int CurrentValue,
    bool IsVisibleToPlayers,
    bool IsTemporary);

[ApiController]
[Route("api/games/{gameId:guid}/clocks")]
[Authorize]
public class ClocksController(IClockService clockService, IHubContext<GameHub> hub) : GameHubControllerBase
{
    private static readonly HashSet<int> ValidSegmentCounts = [4, 6, 8, 10, 12];

    [HttpPost]
    public async Task<IActionResult> Create(Guid gameId, [FromBody] CreateClockRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        if (!ValidSegmentCounts.Contains(request.SegmentCount))
            return BadRequest("SegmentCount must be 4, 6, 8, 10, or 12.");
        if (request.CurrentValue < 0 || request.CurrentValue > request.SegmentCount)
            return BadRequest("CurrentValue must be between 0 and SegmentCount.");

        try
        {
            var dto = await clockService.CreateClockAsync(
                gameId, UserId, request.Name, request.SegmentCount,
                request.CurrentValue, request.IsVisibleToPlayers, request.IsTemporary);

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockAdded", dto);
            if (dto.IsVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockAdded", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockAdded", dto);
            }

            return CreatedAtAction(nameof(Create), new { gameId }, dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{clockId:guid}")]
    public async Task<IActionResult> Update(
        Guid gameId, Guid clockId, [FromBody] UpdateClockRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Name is required.");
        if (!ValidSegmentCounts.Contains(request.SegmentCount))
            return BadRequest("SegmentCount must be 4, 6, 8, 10, or 12.");

        try
        {
            var result = await clockService.UpdateClockAsync(
                gameId, clockId, UserId, request.Name, request.SegmentCount,
                request.CurrentValue, request.IsVisibleToPlayers, request.IsTemporary);

            var dto = result.Updated;
            await hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockUpdated", dto);

            if (dto.IsVisibleToPlayers && result.WasVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockUpdated", dto);
            }
            else if (dto.IsVisibleToPlayers && !result.WasVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockAdded", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockAdded", dto);
            }
            else if (!dto.IsVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockRemoved", clockId);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockRemoved", clockId);
            }

            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("temporary")]
    public async Task<IActionResult> DeleteTemporary(Guid gameId)
    {
        try
        {
            var deletedIds = await clockService.DeleteTemporaryAsync(gameId, UserId);
            await Task.WhenAll(deletedIds.SelectMany(id => new[]
            {
                hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockRemoved", id),
                hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockRemoved", id),
                hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockRemoved", id),
            }));
            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
    }

    [HttpDelete("{clockId:guid}")]
    public async Task<IActionResult> Delete(Guid gameId, Guid clockId)
    {
        try
        {
            await clockService.DeleteClockAsync(gameId, clockId, UserId);

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockRemoved", clockId);
            await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockRemoved", clockId);
            await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockRemoved", clockId);

            return NoContent();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{clockId:guid}/increment")]
    public async Task<IActionResult> Increment(Guid gameId, Guid clockId)
    {
        try
        {
            var dto = await clockService.IncrementAsync(gameId, clockId, UserId);

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockUpdated", dto);
            if (dto.IsVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockUpdated", dto);
            }

            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpPatch("{clockId:guid}/decrement")]
    public async Task<IActionResult> Decrement(Guid gameId, Guid clockId)
    {
        try
        {
            var dto = await clockService.DecrementAsync(gameId, clockId, UserId);

            await hub.Clients.Group(GmGroup(gameId)).SendAsync("ClockUpdated", dto);
            if (dto.IsVisibleToPlayers)
            {
                await hub.Clients.Group(PlayersGroup(gameId)).SendAsync("ClockUpdated", dto);
                await hub.Clients.Group(ObserversGroup(gameId)).SendAsync("ClockUpdated", dto);
            }

            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
