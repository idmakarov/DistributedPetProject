namespace Audit.Api.Entities;

public sealed class AuditLog
{
    public Guid Id { get; init; } // EventId from message
    public Guid UserId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string? IpAddress { get; init; }
    public DateTime OccurredOnUtc { get; init; }
    public DateTime RecordedAtUtc { get; init; } = DateTime.UtcNow;
}