using HeistLog.Infrastructure.Schema;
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

    private Task<bool> IsGmAsync(Guid gameId, string userId) =>
        db.GameParticipants.AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);

    // Ids (as OwnerId strings) of the hidden factions in a game.
    private async Task<HashSet<string>> HiddenFactionOwnerIdsAsync(Guid gameId) =>
        (await db.GameEntities.OfType<Faction>()
            .Where(f => f.GameId == gameId && f.IsHiddenFromPlayers)
            .Select(f => f.Id)
            .ToListAsync())
        .Select(id => id.ToString())
        .ToHashSet();

    // A hidden faction's sheet does not exist as far as a non-GM is concerned.
    private async Task EnsureVisibleAsync(SheetInstance inst, bool isGm)
    {
        if (isGm || inst.OwnerType != "faction" || inst.OwnerId is null) return;
        if ((await HiddenFactionOwnerIdsAsync(inst.GameId)).Contains(inst.OwnerId))
            throw new KeyNotFoundException();
    }

    private async Task<SheetInstance> GetInstanceEntityAsync(Guid gameId, Guid instanceId, bool withValues, bool withNotes = false)
    {
        var query = db.SheetInstances.Include(i => i.Template).AsQueryable();
        if (withValues) query = query.Include(i => i.Values);
        if (withNotes) query = query.Include(i => i.Notes).ThenInclude(n => n.Author);
        return await query.FirstOrDefaultAsync(i => i.Id == instanceId && i.GameId == gameId)
            ?? throw new KeyNotFoundException();
    }

    private static IReadOnlyList<EntityNoteDto> FilterNotes(IEnumerable<SheetNote> notes, string userId)
        => notes
            .Where(n => n.Visibility == NoteVisibility.Public ||
                        (n.Visibility == NoteVisibility.Personal && n.AuthorId == userId))
            .OrderBy(n => n.CreatedAt)
            .Select(n => new EntityNoteDto(
                n.Id, n.Content, n.Visibility.ToString(),
                n.AuthorId, n.Author.DisplayName, n.CreatedAt))
            .ToList()
            .AsReadOnly();

    public async Task<SheetInstanceDto> CreateInstanceAsync(
        Guid gameId, string userId, Guid templateId, string ownerType, string? ownerId,
        IReadOnlyList<SheetValueDto>? initialValues = null, bool? playersCanEdit = null)
    {
        await EnsureGmAsync(gameId, userId);
        return await CreateInstanceCoreAsync(gameId, userId, templateId, ownerType, ownerId, initialValues, playersCanEdit);
    }

    private async Task<SheetInstanceDto> CreateInstanceCoreAsync(
        Guid gameId, string userId, Guid templateId, string ownerType, string? ownerId,
        IReadOnlyList<SheetValueDto>? initialValues, bool? playersCanEdit)
    {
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

        // Seed values: template defaults (repeatable `items`, text-table cell and clock `default`s) first, then caller-provided initialValues override.
        var schema = parser.FromJson(t.SchemaJson);
        var seeded = new Dictionary<string, JsonElement>();

        foreach (var section in schema.Sections)
            foreach (var (path, value) in CollectTemplateDefaults(section.Fields))
            {
                // Template defaults are best-effort: skip any that don't match the field's type/bounds.
                if (resolver.Validate(schema, path, value) == null)
                    seeded[path] = value;
            }

        if (initialValues is { Count: > 0 })
        {
            foreach (var v in initialValues)
            {
                if (v.Value.ValueKind == JsonValueKind.Null) { seeded.Remove(v.FieldPath); continue; }
                var error = resolver.Validate(schema, v.FieldPath, v.Value);
                if (error != null) throw new ArgumentException(error);
                seeded[v.FieldPath] = v.Value;
            }
        }

        var valueDtos = new List<SheetValueDto>();
        foreach (var (path, value) in seeded)
        {
            db.SheetValues.Add(new SheetValue
            {
                Id = Guid.NewGuid(),
                InstanceId = inst.Id,
                FieldPath = path,
                ValueJson = value.GetRawText(),
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedByUserId = userId,
            });
            valueDtos.Add(new SheetValueDto(path, value.Clone()));
        }

        db.SheetInstances.Add(inst);
        await db.SaveChangesAsync();

        return ToDto(inst, t.Name, valueDtos, []);
    }

    public async Task<SheetInstanceDto> CreateCharacterAsync(Guid gameId, string userId, Guid templateId)
    {
        await EnsureParticipantAsync(gameId, userId);

        // The GM runs the game and doesn't play a character.
        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        if (isGm) throw new UnauthorizedAccessException();

        var inPlaybookSet = await db.GamePlaybooks
            .AnyAsync(p => p.GameId == gameId && p.TemplateId == templateId);
        if (!inPlaybookSet)
            throw new ArgumentException("That playbook is not available in this game.");

        var alreadyHasCharacter = await db.SheetInstances
            .AnyAsync(i => i.GameId == gameId && i.OwnerType == "character" && i.OwnerId == userId);
        if (alreadyHasCharacter)
            throw new ArgumentException("You already have a character in this game.");

        return await CreateInstanceCoreAsync(
            gameId, userId, templateId, "character", userId, initialValues: null, playersCanEdit: null);
    }

    // Walk the schema and yield (fieldPath, value) for every repeatable `items` default.
    // Sections are transparent to field paths; only a repeatable's index adds a path segment.
    private static IEnumerable<(string Path, JsonElement Value)> CollectTemplateDefaults(
        IEnumerable<SchemaField> fields, string prefix = "")
    {
        foreach (var f in fields)
        {
            switch (f.Type)
            {
                case "section" when f.Fields is not null:
                    foreach (var d in CollectTemplateDefaults(f.Fields, prefix))
                        yield return d;
                    break;

                case "repeatable" when f.Items is { Count: > 0 }:
                    for (var i = 0; i < f.Items.Count; i++)
                        foreach (var kv in f.Items[i])
                            yield return ($"{prefix}{f.Id}[{i}].{kv.Key}", ToElement(kv.Value));
                    break;

                case "text-table" when f.TableRows is not null:
                    foreach (var row in f.TableRows)
                        foreach (var cell in row.Cells)
                            if (cell.Default is not null && TextOf(cell.Default) is { Length: > 0 } text)
                                yield return ($"{prefix}{f.Id}.{row.Id}.{cell.Id}", JsonSerializer.SerializeToElement(text));
                    break;

                // YAML scalars arrive as strings; store the clock fill as a JSON number.
                case "clock" when SchemaValues.TryGetInt(f.Default, out var fill) && fill > 0:
                    yield return ($"{prefix}{f.Id}", JsonSerializer.SerializeToElement(fill));
                    break;
            }
        }
    }

    private static string? TextOf(object value) =>
        value is JsonElement je ? (je.ValueKind == JsonValueKind.String ? je.GetString() : je.GetRawText()) : value.ToString();

    private static JsonElement ToElement(object? value) =>
        value is JsonElement je ? je : JsonSerializer.SerializeToElement(value);

    public async Task<IReadOnlyList<SheetInstanceSummaryDto>> ListInstancesAsync(Guid gameId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        var list = await db.SheetInstances
            .Where(i => i.GameId == gameId)
            .OrderBy(i => i.CreatedAt)
            .Select(i => new SheetInstanceSummaryDto(
                i.Id, i.Template.Name, i.OwnerType, i.OwnerId, i.PlayersCanEdit))
            .ToListAsync();
        if (await IsGmAsync(gameId, userId)) return list;
        var hidden = await HiddenFactionOwnerIdsAsync(gameId);
        return list.Where(i => !(i.OwnerType == "faction" && i.OwnerId != null && hidden.Contains(i.OwnerId))).ToList();
    }

    public async Task<SheetInstanceDto> GetInstanceAsync(Guid gameId, Guid instanceId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: true, withNotes: true);
        await EnsureVisibleAsync(inst, await IsGmAsync(gameId, userId));
        var values = inst.Values.Select(ToValueDto).ToList();
        var notes = FilterNotes(inst.Notes, userId);
        return ToDto(inst, inst.Template.Name, values, notes);
    }

    public async Task<string> GetOwnerTypeAsync(Guid gameId, Guid instanceId) =>
        await db.SheetInstances
            .Where(i => i.GameId == gameId && i.Id == instanceId)
            .Select(i => i.OwnerType)
            .FirstOrDefaultAsync() ?? throw new KeyNotFoundException();

    public async Task<string> DeleteInstanceAsync(Guid gameId, Guid instanceId, string userId)
    {
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);
        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);
        var isOwner = inst.OwnerType == "character" && inst.OwnerId == userId;
        if (!isGm && !isOwner) throw new UnauthorizedAccessException();

        var ownerType = inst.OwnerType;
        db.SheetInstances.Remove(inst);   // cascade removes values
        await db.SaveChangesAsync();
        return ownerType;
    }

    public async Task<bool> SetPlayersCanEditAsync(Guid gameId, Guid instanceId, string userId, bool value)
    {
        await EnsureGmAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);
        if (inst.OwnerType == "faction")
            throw new ArgumentException("Only the GM can edit a faction's sheet.");
        inst.PlayersCanEdit = value;
        await db.SaveChangesAsync();
        return value;
    }

    public async Task<(Guid, string, string, JsonElement?)> PatchFieldAsync(
        Guid gameId, Guid instanceId, string userId, string fieldPath, JsonElement? value)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: true);

        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);

        await EnsureVisibleAsync(inst, isGm);
        var canEdit = inst.OwnerType switch
        {
            "crew" => isGm || inst.PlayersCanEdit,
            "faction" => isGm,
            _ => inst.OwnerId == userId,       // character sheet: only the owning player (GM is read-only)
        };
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
            return (instanceId, inst.OwnerType, fieldPath, null);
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
        return (instanceId, inst.OwnerType, fieldPath, value);
    }

    private static SheetValueDto ToValueDto(SheetValue v) =>
        new(v.FieldPath, JsonDocument.Parse(v.ValueJson).RootElement.Clone());

    private static SheetInstanceDto ToDto(SheetInstance i, string templateName,
        IReadOnlyList<SheetValueDto> values, IReadOnlyList<EntityNoteDto> notes) =>
        new(i.Id, i.GameId, i.TemplateId, templateName, i.OwnerType, i.OwnerId, i.PlayersCanEdit,
            i.TemplateSchemaSnapshot, values, notes);

    // ── faction sheets ───────────────────────────────────────────────────────

    public async Task<Guid> CreateFactionSheetAsync(Guid gameId, string userId, Guid templateId, Guid factionId)
    {
        await EnsureGmAsync(gameId, userId);
        var dto = await CreateInstanceCoreAsync(
            gameId, userId, templateId, "faction", factionId.ToString(), initialValues: null, playersCanEdit: false);
        return dto.Id;
    }

    public async Task ApplyFactionTemplateAsync(Guid gameId, string userId, Guid templateId)
    {
        await EnsureGmAsync(gameId, userId);
        var template = await db.SheetTemplates.FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted)
            ?? throw new KeyNotFoundException();
        var schema = parser.FromJson(template.SchemaJson);

        var factionIds = await db.GameEntities.OfType<Faction>()
            .Where(f => f.GameId == gameId)
            .Select(f => f.Id)
            .ToListAsync();
        var sheets = await db.SheetInstances
            .Include(i => i.Values)
            .Where(i => i.GameId == gameId && i.OwnerType == "faction")
            .ToListAsync();

        foreach (var sheet in sheets)
        {
            sheet.TemplateId = template.Id;
            sheet.TemplateSchemaSnapshot = template.SchemaJson;
            foreach (var v in sheet.Values.ToList())
            {
                using var doc = JsonDocument.Parse(v.ValueJson);
                if (resolver.Validate(schema, v.FieldPath, doc.RootElement.Clone()) != null)
                    db.SheetValues.Remove(v);
            }
        }
        await db.SaveChangesAsync();

        var withSheet = sheets.Select(s => s.OwnerId).ToHashSet();
        foreach (var id in factionIds.Where(id => !withSheet.Contains(id.ToString())))
            await CreateInstanceCoreAsync(gameId, userId, template.Id, "faction", id.ToString(), null, false);
    }

    public async Task<bool> IsGmOnlySheetAsync(Guid gameId, Guid instanceId)
    {
        var inst = await db.SheetInstances
            .Where(i => i.GameId == gameId && i.Id == instanceId)
            .Select(i => new { i.OwnerType, i.OwnerId })
            .FirstOrDefaultAsync();
        if (inst is null || inst.OwnerType != "faction" || inst.OwnerId is null) return false;
        return (await HiddenFactionOwnerIdsAsync(gameId)).Contains(inst.OwnerId);
    }

    public async Task<EntityNoteDto> AddNoteAsync(
        Guid gameId, Guid instanceId, string userId, string content, string visibility)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);   // ensures instance is in this game
        await EnsureVisibleAsync(inst, await IsGmAsync(gameId, userId));

        if (!Enum.TryParse<NoteVisibility>(visibility, ignoreCase: true, out var vis))
            throw new ArgumentException($"Invalid visibility: {visibility}");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException();

        var note = new SheetNote
        {
            Id = Guid.NewGuid(),
            InstanceId = instanceId,
            AuthorId = userId,
            Content = content,
            Visibility = vis,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.SheetNotes.Add(note);
        await db.SaveChangesAsync();

        return new EntityNoteDto(note.Id, note.Content, note.Visibility.ToString(),
            note.AuthorId, user.DisplayName, note.CreatedAt);
    }

    public async Task<EntityNoteDeleteResult> DeleteNoteAsync(
        Guid gameId, Guid instanceId, Guid noteId, string userId)
    {
        await EnsureParticipantAsync(gameId, userId);
        var inst = await GetInstanceEntityAsync(gameId, instanceId, withValues: false);   // ensures instance is in this game
        await EnsureVisibleAsync(inst, await IsGmAsync(gameId, userId));

        var isGm = await db.GameParticipants
            .AnyAsync(p => p.GameId == gameId && p.UserId == userId && p.Role == GameRole.GM);

        var note = await db.SheetNotes
            .FirstOrDefaultAsync(n => n.Id == noteId && n.InstanceId == instanceId)
            ?? throw new KeyNotFoundException();

        if (note.AuthorId != userId && !isGm) throw new UnauthorizedAccessException();

        var result = new EntityNoteDeleteResult(
            note.Id, note.InstanceId, note.Visibility.ToString(), note.AuthorId);

        db.SheetNotes.Remove(note);
        await db.SaveChangesAsync();
        return result;
    }
}
