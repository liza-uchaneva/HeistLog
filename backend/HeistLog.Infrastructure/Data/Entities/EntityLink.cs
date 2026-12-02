namespace HeistLog.Infrastructure.Data.Entities;

// A GM-written link between two people and/or factions ("owes money to", "blood feud").
// Any number of links may connect the same two, in either direction. Places are never linked.
public class EntityLink
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Guid FromEntityId { get; set; }
    public GameEntity From { get; set; } = null!;
    public Guid ToEntityId { get; set; }
    public GameEntity To { get; set; } = null!;
    public string Label { get; set; } = "";
    // One of LinkColors.All: red, amber, green, blue, purple, grey.
    public string Color { get; set; } = "grey";
    // Mutual links read both ways; the map draws them without an arrowhead.
    public bool IsMutual { get; set; }
    public bool IsHiddenFromPlayers { get; set; }
    public DateTime CreatedAt { get; set; }
}
