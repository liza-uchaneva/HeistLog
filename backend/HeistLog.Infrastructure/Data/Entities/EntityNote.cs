using HeistLog.Infrastructure.Identity;

namespace HeistLog.Infrastructure.Data.Entities;

public class EntityNote
{
    public Guid Id { get; set; }
    public Guid EntityId { get; set; }
    public GameEntity Entity { get; set; } = null!;
    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public NoteVisibility Visibility { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
