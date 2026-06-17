namespace HeistLog.Application.DTOs;

public record PersonClockResult(PersonDto GmView, PersonDto PlayerView);
public record PlaceClockResult(PlaceDto GmView, PlaceDto PlayerView);
