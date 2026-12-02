// backend/HeistLog.Application/Interfaces/IEntityService.cs
using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface IEntityService
{
    // --- People ---
    Task<IReadOnlyList<PersonDto>> GetPeopleAsync(Guid gameId, string userId);
    Task<PersonDto> CreatePersonAsync(Guid gameId, string userId, string name, string? description);
    Task<PersonDto> UpdatePersonAsync(Guid gameId, Guid entityId, string userId, string name, string? description);
    Task<PersonVisibilityResult> TogglePersonVisibilityAsync(Guid gameId, Guid entityId, string userId, bool isHidden);
    Task<PersonDto> UploadPersonImageAsync(Guid gameId, Guid entityId, string userId, Stream imageStream, string extension);
    Task<PersonDto> DeletePersonImageAsync(Guid gameId, Guid entityId, string userId);
    Task<PersonClockResult> LinkClockToPersonAsync(Guid gameId, Guid entityId, Guid clockId, string userId);
    // What players see of a person: no hidden-faction badges, no Personal notes, no hidden clocks.
    Task<PersonDto> GetPersonPlayerViewAsync(Guid gameId, Guid entityId);
    Task<PersonClockResult> UnlinkClockFromPersonAsync(Guid gameId, Guid entityId, Guid clockId, string userId);

    // --- Places ---
    Task<IReadOnlyList<PlaceDto>> GetPlacesAsync(Guid gameId, string userId);
    Task<PlaceDto> CreatePlaceAsync(Guid gameId, string userId, string name, string? description);
    Task<PlaceDto> UpdatePlaceAsync(Guid gameId, Guid entityId, string userId, string name, string? description);
    Task<PlaceVisibilityResult> TogglePlaceVisibilityAsync(Guid gameId, Guid entityId, string userId, bool isHidden);
    Task<PlaceDto> UploadPlaceImageAsync(Guid gameId, Guid entityId, string userId, Stream imageStream, string extension);
    Task<PlaceDto> DeletePlaceImageAsync(Guid gameId, Guid entityId, string userId);
    Task<PlaceClockResult> LinkClockToPlaceAsync(Guid gameId, Guid entityId, Guid clockId, string userId);
    Task<PlaceClockResult> UnlinkClockFromPlaceAsync(Guid gameId, Guid entityId, Guid clockId, string userId);

    // --- Shared ---
    Task<bool> DeleteEntityAsync(Guid gameId, Guid entityId, string userId);
    Task<EntityNoteDto> AddNoteAsync(Guid gameId, Guid entityId, string userId, string content, string visibility);
    Task<EntityNoteDeleteResult> DeleteNoteAsync(Guid gameId, Guid entityId, Guid noteId, string userId);
}
