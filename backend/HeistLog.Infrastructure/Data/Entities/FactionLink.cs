namespace HeistLog.Infrastructure.Data.Entities;

// A GM-written link from one faction to another ("owes money to", "blood feud").
// Any number of links may connect the same two factions, in either direction.
public class FactionLink
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Guid FromFactionId { get; set; }
    public Faction From { get; set; } = null!;
    public Guid ToFactionId { get; set; }
    public Faction To { get; set; } = null!;
    public string Label { get; set; } = "";
    // One of FactionLinkColors.All: red, amber, green, blue, purple, grey.
    public string Color { get; set; } = "grey";
    // Mutual links read both ways; the map draws them without an arrowhead.
    public bool IsMutual { get; set; }
    public bool IsHiddenFromPlayers { get; set; }
    public DateTime CreatedAt { get; set; }
}
