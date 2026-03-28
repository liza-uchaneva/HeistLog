// backend/HeistLog.Api/Controllers/ClocksController.cs
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HeistLog.Api.Controllers;

public record CreateClockRequest(string Name, int SegmentCount, int CurrentValue, bool IsVisibleToPlayers);
public record UpdateClockRequest(string Name, int SegmentCount, int CurrentValue, bool IsVisibleToPlayers);

[ApiController]
[Route("api/games/{gameId:guid}/clocks")]
[Authorize]
public class ClocksController(IClockService clockService) : ControllerBase
{
    private static readonly HashSet<int> ValidSegmentCounts = [4, 6, 8, 10, 12];

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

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
                request.CurrentValue, request.IsVisibleToPlayers);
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
                request.CurrentValue, request.IsVisibleToPlayers);
            return Ok(result.Updated);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [HttpDelete("{clockId:guid}")]
    public async Task<IActionResult> Delete(Guid gameId, Guid clockId)
    {
        try
        {
            await clockService.DeleteClockAsync(gameId, clockId, UserId);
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
            return Ok(dto);
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (KeyNotFoundException) { return NotFound(); }
    }
}
