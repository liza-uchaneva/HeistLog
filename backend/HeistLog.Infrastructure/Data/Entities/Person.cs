namespace HeistLog.Infrastructure.Data.Entities;

public class Person : GameEntity
{
    public List<FactionMember> Memberships { get; set; } = [];
    // The GM put this person on the map by hand (people with links appear there anyway).
    public bool IsOnMap { get; set; }
}
