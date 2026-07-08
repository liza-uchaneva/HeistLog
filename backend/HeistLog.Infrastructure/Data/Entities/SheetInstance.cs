namespace HeistLog.Infrastructure.Data.Entities;

public class SheetInstance
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public Guid TemplateId { get; set; }
    public SheetTemplate Template { get; set; } = null!;
    public string TemplateSchemaSnapshot { get; set; } = string.Empty;
    public string OwnerType { get; set; } = "crew";   // "crew" | "character"
    public string? OwnerId { get; set; }
    public bool PlayersCanEdit { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<SheetValue> Values { get; set; } = [];
    public List<SheetNote> Notes { get; set; } = [];
}
