using System.Text.Json;

namespace HeistLog.Application.DTOs;

public record TemplateDto(
    Guid Id, string Name, string Game, string SheetType, DateTimeOffset CreatedAt, bool InUse);

public record SheetValueDto(string FieldPath, JsonElement Value);

public record SheetInstanceDto(
    Guid Id, Guid GameId, Guid TemplateId, string TemplateName,
    string OwnerType, string? OwnerId, bool PlayersCanEdit,
    string SchemaJson, IReadOnlyList<SheetValueDto> Values,
    IReadOnlyList<EntityNoteDto> Notes);

public record SheetInstanceSummaryDto(
    Guid Id, string TemplateName, string OwnerType, string? OwnerId, bool PlayersCanEdit);

public record BundledTemplateDto(string Name, string Game, string SheetType, string FileName);
