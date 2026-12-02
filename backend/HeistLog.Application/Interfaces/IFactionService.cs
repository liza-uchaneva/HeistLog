using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

// All visibility filtering for factions happens here: a non-GM never receives a hidden faction.
public interface IFactionService
{
    Task<IReadOnlyList<FactionSummaryDto>> ListAsync(Guid gameId, string userId);
    Task<FactionDto> GetAsync(Guid gameId, Guid factionId, string userId);
    Task<FactionResult> CreateAsync(Guid gameId, string userId, string name, string? description);
    Task<FactionResult> UpdateAsync(Guid gameId, Guid factionId, string userId, string name, string? description);
    Task<FactionResult> SetHiddenAsync(Guid gameId, Guid factionId, string userId, bool isHidden);
    Task<FactionChange> DeleteAsync(Guid gameId, Guid factionId, string userId);
    Task<FactionResult> UploadImageAsync(Guid gameId, Guid factionId, string userId, Stream image, string extension);
    Task<FactionResult> DeleteImageAsync(Guid gameId, Guid factionId, string userId);
    Task<FactionResult> LinkClockAsync(Guid gameId, Guid factionId, Guid clockId, string userId);
    Task<FactionResult> UnlinkClockAsync(Guid gameId, Guid factionId, Guid clockId, string userId);
    Task<FactionNoteResult> AddNoteAsync(Guid gameId, Guid factionId, string userId, string content, string visibility);
    Task<FactionResult> SetCrewStatusAsync(Guid gameId, Guid factionId, string userId, int value);
    Task<FactionLinkResult> CreateLinkAsync(Guid gameId, string userId, FactionLinkInput input);
    Task<FactionLinkResult> UpdateLinkAsync(Guid gameId, Guid linkId, string userId, FactionLinkInput input);
    Task<FactionLinkResult> DeleteLinkAsync(Guid gameId, Guid linkId, string userId);
    Task<FactionResult> AddMemberAsync(Guid gameId, Guid factionId, Guid personId, string userId);
    Task<FactionResult> SetMemberHiddenAsync(Guid gameId, Guid factionId, Guid personId, string userId, bool isHidden);
    Task<FactionResult> RemoveMemberAsync(Guid gameId, Guid factionId, Guid personId, string userId);
    Task<FactionGraphDto> GetGraphAsync(Guid gameId, string userId);
    // nodeId is "crew" or a faction id. GM only.
    Task<FactionChange> SetMapPositionAsync(Guid gameId, string userId, string nodeId, double x, double y);
    Task<FactionTemplateDto?> GetTemplateAsync(Guid gameId, string userId);
    Task SetTemplateAsync(Guid gameId, string userId, Guid templateId);
    Task<FactionNoteDeleteResult> DeleteNoteAsync(Guid gameId, Guid factionId, Guid noteId, string userId);
}
