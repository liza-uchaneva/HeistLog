// backend/HeistLog.Application/Interfaces/IClockService.cs
using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IClockService
{
    Task<ClockDto> CreateClockAsync(
        Guid gameId, string userId, string name,
        int segmentCount, int currentValue, bool isVisibleToPlayers);

    Task<ClockUpdateResult> UpdateClockAsync(
        Guid gameId, Guid clockId, string userId,
        string name, int segmentCount, int currentValue, bool isVisibleToPlayers);

    Task DeleteClockAsync(Guid gameId, Guid clockId, string userId);

    Task<ClockDto> IncrementAsync(Guid gameId, Guid clockId, string userId);

    Task<ClockDto> DecrementAsync(Guid gameId, Guid clockId, string userId);
}
