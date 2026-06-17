// backend/HeistLog.Infrastructure/Data/Entities/Clock.cs
namespace HeistLog.Infrastructure.Data.Entities;

public class Clock
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public int SegmentCount { get; set; }
    public int CurrentValue { get; set; }
    public bool IsVisibleToPlayers { get; set; }
    public bool IsTemporary { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
