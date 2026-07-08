using HeistLog.Infrastructure.Identity;

namespace HeistLog.Infrastructure.Data.Entities;

public class SheetNote
{
    public Guid Id { get; set; }
    public Guid InstanceId { get; set; }
    public SheetInstance Instance { get; set; } = null!;
    public string AuthorId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;
    public string Content { get; set; } = string.Empty;
    public NoteVisibility Visibility { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
