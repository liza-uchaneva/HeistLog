namespace HeistLog.Infrastructure.Data.Entities;

// A person belonging to a faction. A person can belong to several factions.
public class FactionMember
{
    public Guid FactionId { get; set; }
    public Faction Faction { get; set; } = null!;
    public Guid PersonId { get; set; }
    public Person Person { get; set; } = null!;
    // Hidden memberships are GM-only: players see neither the member row nor the person's badge.
    public bool IsHiddenFromPlayers { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
