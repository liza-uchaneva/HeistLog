using System.Text.Json;
using HeistLog.Application.DTOs;

namespace HeistLog.Application.Interfaces;

public interface ISheetService
{
    Task<SheetInstanceDto> CreateInstanceAsync(
        Guid gameId, string userId, Guid templateId, string ownerType, string? ownerId,
        IReadOnlyList<SheetValueDto>? initialValues = null, bool? playersCanEdit = null);
    Task<SheetInstanceDto> CreateCharacterAsync(Guid gameId, string userId, Guid templateId);
    Task<IReadOnlyList<SheetInstanceSummaryDto>> ListInstancesAsync(Guid gameId, string userId);
    Task<SheetInstanceDto> GetInstanceAsync(Guid gameId, Guid instanceId, string userId);
    Task<string> GetOwnerTypeAsync(Guid gameId, Guid instanceId);
    Task<string> DeleteInstanceAsync(Guid gameId, Guid instanceId, string userId);
    Task<bool> SetPlayersCanEditAsync(Guid gameId, Guid instanceId, string userId, bool value);

    Task<EntityNoteDto> AddNoteAsync(Guid gameId, Guid instanceId, string userId, string content, string visibility);
    Task<EntityNoteDeleteResult> DeleteNoteAsync(Guid gameId, Guid instanceId, Guid noteId, string userId);

    /// <summary>
    /// Validates and applies a single field change. value=null deletes the value.
    /// Returns the (instanceId, fieldPath, value) to broadcast. Throws ArgumentException on
    /// invalid path/value, UnauthorizedAccessException on permission failure, KeyNotFoundException if missing.
    /// </summary>
    Task<(Guid instanceId, string ownerType, string fieldPath, JsonElement? value)> PatchFieldAsync(
        Guid gameId, Guid instanceId, string userId, string fieldPath, JsonElement? value);
}
