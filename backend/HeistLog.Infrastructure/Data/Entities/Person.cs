namespace HeistLog.Infrastructure.Data.Entities;

public class Person : GameEntity
{
    public List<FactionMember> Memberships { get; set; } = [];
}
