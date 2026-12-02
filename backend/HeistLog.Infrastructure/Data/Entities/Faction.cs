namespace HeistLog.Infrastructure.Data.Entities;

public class Faction : GameEntity
{
    // The crew's standing with this faction, −3..+3.
    public int CrewStatus { get; set; }
    // Where the GM placed this faction on the relationships map; null = not placed yet.
    public double? MapX { get; set; }
    public double? MapY { get; set; }
    public List<FactionMember> Members { get; set; } = [];
    public List<FactionLink> OutgoingLinks { get; set; } = [];
    public List<FactionLink> IncomingLinks { get; set; } = [];
}
