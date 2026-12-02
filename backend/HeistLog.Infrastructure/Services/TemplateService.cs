using HeistLog.Application.DTOs;
using HeistLog.Application.Interfaces;
using HeistLog.Application.Schema;
using HeistLog.Infrastructure.Data;
using HeistLog.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HeistLog.Infrastructure.Services;

public class TemplateService(AppDbContext db, ISchemaParser parser) : ITemplateService
{
    public async Task<TemplateDto> UploadAsync(string ownerId, string yaml)
    {
        var schema = parser.Parse(yaml);          // throws SchemaValidationException on bad input
        var json = parser.ToJson(schema);

        var name = schema.Meta.Variant is { Length: > 0 } v
            ? $"{v} {schema.Meta.SheetType}"
            : $"{schema.Meta.Game} {schema.Meta.SheetType}";

        var t = new SheetTemplate
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId,
            Name = name,
            Game = schema.Meta.Game,
            SheetType = schema.Meta.SheetType,
            SchemaJson = json,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.SheetTemplates.Add(t);
        await db.SaveChangesAsync();
        return new TemplateDto(t.Id, t.Name, t.Game, t.SheetType, t.CreatedAt, InUse: false);
    }

    public async Task<IReadOnlyList<TemplateDto>> ListAsync(string ownerId)
    {
        var rows = await db.SheetTemplates
            .Where(t => t.OwnerId == ownerId && !t.IsDeleted)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new
            {
                t.Id, t.Name, t.Game, t.SheetType, t.CreatedAt,
                InUse = db.SheetInstances.Any(i => i.TemplateId == t.Id)
                     || db.GamePlaybooks.Any(p => p.TemplateId == t.Id)
                     || db.Games.Any(g => g.FactionTemplateId == t.Id),
            })
            .ToListAsync();

        return rows
            .Select(r => new TemplateDto(r.Id, r.Name, r.Game, r.SheetType, r.CreatedAt, r.InUse))
            .ToList();
    }

    public async Task DeleteAsync(string ownerId, Guid templateId)
    {
        var t = await db.SheetTemplates
            .FirstOrDefaultAsync(x => x.Id == templateId && x.OwnerId == ownerId && !x.IsDeleted)
            ?? throw new KeyNotFoundException();

        var inUse = await db.SheetInstances.AnyAsync(i => i.TemplateId == templateId)
                    || await db.GamePlaybooks.AnyAsync(p => p.TemplateId == templateId)
                    || await db.Games.AnyAsync(g => g.FactionTemplateId == templateId);
        if (inUse) throw new InvalidOperationException("Template is in use and cannot be deleted.");

        t.IsDeleted = true;
        await db.SaveChangesAsync();
    }

    public string PreviewSchemaJson(string yaml)
    {
        var schema = parser.Parse(yaml);   // throws SchemaValidationException on bad input
        return parser.ToJson(schema);
    }

    public async Task<string> GetSchemaJsonAsync(string ownerId, Guid templateId)
    {
        var t = await db.SheetTemplates
            .FirstOrDefaultAsync(x => x.Id == templateId && x.OwnerId == ownerId && !x.IsDeleted)
            ?? throw new KeyNotFoundException();
        return t.SchemaJson;
    }
}
