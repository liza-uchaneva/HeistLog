namespace HeistLog.Infrastructure.Data.Entities;

// A character template made available in a specific game. Players create characters
// by choosing one of the game's playbooks. Templates stay global/reusable; this row
// is the per-game membership link.
public class GamePlaybook
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public Guid TemplateId { get; set; }
    public SheetTemplate Template { get; set; } = null!;
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
