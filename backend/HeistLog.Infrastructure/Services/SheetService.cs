using System.Text.Json;
using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class SheetService(AppDbContext db, ISchemaParser parser, IFieldPathResolver resolver) : ISheetService
{
    private async Task EnsureGmAsync(Guid gameId, string userId)
    {
        var ok = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        if (!ok) throw new UnauthorizedAccessException();
    }

    private async Task EnsureParticipantAsync(Guid gameId, string userId)
    {
        var ok = await db.GameParticipants.AnyAsync(p => p.GameId == gameId && p.UserId == userId);
        if (!ok) throw new UnauthorizedAccessException();
    }

    private async Task<SheetInstance> GetInstanceEntityAsync(Guid gameId, Guid instanceId, bool withValues)
    {
        var query = db.SheetInstances.Include(i => i.Template).AsQueryable();
        if (withValues) query = query.Include(i => i.Values);
        return await query.FirstOrDefaultAsync(i => i.Id == instanceId && i.GameId == gameId)
            ?? throw new KeyNotFoundException();
    }

    public async Task<SheetInstanceDto> CreateInstanceAsync(
        Guid gameId, string userId, Guid templateId, string ownerType, string? ownerId,
        IReadOnlyList<SheetValueDto>? initialValues = null, bool? playersCanEdit = null)
    {
        await EnsureGmAsync(gameId, userId);
        var t = await db.SheetTemplates.FirstOrDefaultAsync(x => x.Id == templateId && !x.IsDeleted)
            ?? throw new KeyNotFoundException();

        var inst = new SheetInstance
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            TemplateId = t.Id,
            TemplateSchemaSnapshot = t.SchemaJson,
            OwnerType = ownerType,
            OwnerId = ownerId,
            PlayersCanEdit = playersCanEdit ?? (ownerType != "crew"),
            CreatedAt = DateTimeOffset.UtcNow,
        };

        var valueDtos = new List<SheetValueDto>();
        if (initialValues is { Count: > 0 })
        {
            var schema = parser.FromJson(t.SchemaJson);
            foreach (var v in initialValues)
            {
                if (v.Value.ValueKind == JsonValueKind.Null) continue;
                var error = resolver.Validate(schema, v.FieldPath, v.Value);
                if (error != null) throw new ArgumentException(error);
                db.SheetValues.Add(new SheetValue
                {
                    Id = Guid.NewGuid(),
                    InstanceId = inst.Id,
                    FieldPath = v.FieldPath,
                    ValueJson = v.Value.GetRawText(),
                    UpdatedAt = DateTimeOffset.UtcNow,
                    UpdatedByUserId = userId,
                });
                valueDtos.Add(new SheetValueDto(v.FieldPath, v.Value.Clone()));
            }
        }

        db.SheetInstances.Add(inst);
        await db.SaveChangesAsync();

        return ToDto(inst, t.Name, valueDtos);
    }

    public async Task<IReadOnlyList<SheetInstanceSummaryDto>> ListInstancesAsync(Guid gameId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        return await db.SheetInstances
            .Where(i => i.GameId == gameId)
            .OrderBy(i => i.CreatedAt)
            .Select(i => new SheetInstanceSummaryDto(
                i.Id, i.Template.Name, i.OwnerType, i.OwnerId, i.PlayersCanEdit))
            .ToListAsync();
    }

    public async Task<SheetInstanceDto> GetInstanceAsync(Guid gameId, Guid instanceId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: true);
        var values = inst.Values.Select(ToValueDto).ToList();
        return ToDto(inst, inst.Template.Name, values);
    }

    public async Task DeleteInstanceAsync(Guid gameId, Guid instanceId, string userId)
    {
        await EnsureGmAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);
        db.SheetInstances.Remove(inst);   // cascade removes values
        await db.SaveChangesAsync();
    }

    public async Task<bool> SetPlayersCanEditAsync(Guid gameId, Guid instanceId, string userId, bool value)
    {
        await EnsureGmAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);
        inst.PlayersCanEdit = value;
        await db.SaveChangesAsync();
        return value;
    }

    public async Task<(Guid, string, JsonElement?)> PatchFieldAsync(
        Guid gameId, Guid instanceId, string userId, string fieldPath, JsonElement? value)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: true);

        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);

        var canEdit = inst.OwnerType == "crew"
            ? (isGm || inst.PlayersCanEdit)
            : inst.OwnerId == userId;          // character sheet: only the owning player (GM is read-only)
        if (!canEdit) throw new UnauthorizedAccessException();

        var schema = parser.FromJson(inst.TemplateSchemaSnapshot);
        var error = resolver.Validate(schema, fieldPath, value);
        if (error != null) throw new ArgumentException(error);

        var existing = inst.Values.FirstOrDefault(v => v.FieldPath == fieldPath);

        if (value is null || value.Value.ValueKind == JsonValueKind.Null)
        {
            if (existing != null)
            {
                db.SheetValues.Remove(existing);
                await db.SaveChangesAsync();
            }
            return (instanceId, fieldPath, null);
        }

        var json = value.Value.GetRawText();
        if (existing == null)
        {
            db.SheetValues.Add(new SheetValue
            {
                Id = Guid.NewGuid(),
                InstanceId = instanceId,
                FieldPath = fieldPath,
                ValueJson = json,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedByUserId = userId,
            });
        }
        else
        {
            existing.ValueJson = json;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
            existing.UpdatedByUserId = userId;
        }
        await db.SaveChangesAsync();
        return (instanceId, fieldPath, value);
    }

    private static SheetValueDto ToValueDto(SheetValue v) =>
        new(v.FieldPath, JsonDocument.Parse(v.ValueJson).RootElement.Clone());

    private static SheetInstanceDto ToDto(SheetInstance i, string templateName, IReadOnlyList<SheetValueDto> values) =>
        new(i.Id, i.GameId, i.TemplateId, templateName, i.OwnerType, i.OwnerId, i.PlayersCanEdit,
            i.TemplateSchemaSnapshot, values);
}
