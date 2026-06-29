namespace HeistLog.Infrastructure.Data.Entities;

public class SheetValue
{
    public Guid Id { get; set; }
    public Guid InstanceId { get; set; }
    public SheetInstance Instance { get; set; } = null!;
    public string FieldPath { get; set; } = string.Empty;
    public string ValueJson { get; set; } = string.Empty;   // JSON scalar: bool | number | string
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string UpdatedByUserId { get; set; } = string.Empty;
}
