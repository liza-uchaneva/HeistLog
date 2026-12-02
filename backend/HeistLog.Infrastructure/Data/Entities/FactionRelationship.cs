namespace HeistLog.Infrastructure.Data.Entities;

// How one faction sees another (directional), −3..+3. A missing row means 0 (Neutral);
// a row with value 0 is never stored.
public class FactionRelationship
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Guid FromFactionId { get; set; }
    public Faction From { get; set; } = null!;
    public Guid ToFactionId { get; set; }
    public Faction To { get; set; } = null!;
    public int Value { get; set; }
}
