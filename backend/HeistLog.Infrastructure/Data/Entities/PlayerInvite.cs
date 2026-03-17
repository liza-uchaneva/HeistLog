using HeistLog.Infrastructure.Identity;

namespace HeistLog.Infrastructure.Data.Entities;

public class PlayerInvite
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;
    public Guid Token { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ExpiresAt { get; set; }
    public string? UsedByUserId { get; set; }
    public ApplicationUser? UsedBy { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
