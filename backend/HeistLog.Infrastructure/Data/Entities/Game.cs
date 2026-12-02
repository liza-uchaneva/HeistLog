using HeistLog.Infrastructure.Identity;

namespace HeistLog.Infrastructure.Data.Entities;

public class Game
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // The one template every faction's sheet is built from; null = factions have no custom fields.
    public Guid? FactionTemplateId { get; set; }
    public SheetTemplate? FactionTemplate { get; set; }

    // Where the GM placed the crew node on the relationships map; null = not placed yet.
    public double? CrewMapX { get; set; }
    public double? CrewMapY { get; set; }

    public ICollection<GameParticipant> Participants { get; set; } = new List<GameParticipant>();
    public ICollection<PlayerInvite> Invites { get; set; } = new List<PlayerInvite>();
    public ICollection<Clock> Clocks { get; set; } = new List<Clock>();
    public ICollection<GameEntity> Entities { get; set; } = new List<GameEntity>();
}
