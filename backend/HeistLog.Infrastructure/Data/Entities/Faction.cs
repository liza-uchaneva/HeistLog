namespace HeistLog.Infrastructure.Data.Entities;

public class Faction : GameEntity
{
    // The crew's standing with this faction, −3..+3.
    public int CrewStatus { get; set; }
    public List<FactionMember> Members { get; set; } = [];
    public List<FactionRelationship> OutgoingRelationships { get; set; } = [];
}
