using HeistLog.Infrastructure.Identity;

namespace HeistLog.Infrastructure.Data.Entities;

public abstract class GameEntity
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public bool IsHiddenFromPlayers { get; set; }
    // Where the GM placed this person/faction on the relationships map; null = not placed yet.
    public double? MapX { get; set; }
    public double? MapY { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;
    public ICollection<EntityNote> Notes { get; set; } = new List<EntityNote>();
    public ICollection<EntityClockLink> ClockLinks { get; set; } = new List<EntityClockLink>();
    // Links to/from other people and factions (never set on places).
    public List<EntityLink> OutgoingLinks { get; set; } = [];
    public List<EntityLink> IncomingLinks { get; set; } = [];
}
