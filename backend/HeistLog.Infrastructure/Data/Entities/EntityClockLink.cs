namespace HeistLog.Infrastructure.Data.Entities;

public class EntityClockLink
{
    public Guid EntityId { get; set; }
    public GameEntity Entity { get; set; } = null!;
    public Guid ClockId { get; set; }
    public Clock Clock { get; set; } = null!;
}
