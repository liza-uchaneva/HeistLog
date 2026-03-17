namespace HeistLog.Infrastructure.Data.Entities;

public class ObserverLink
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public Guid Token { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsRevoked { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
