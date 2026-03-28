namespace HeistLog.Application.DTOs;

public record ClockUpdateResult(ClockDto Updated, bool WasVisibleToPlayers);
