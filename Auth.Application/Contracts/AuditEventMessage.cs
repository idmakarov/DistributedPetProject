namespace Auth.Application.Contracts;

public sealed record AuditEventMessage(
    Guid EventId,
    Guid UserId,
    string Action,      // e.g. "UserLoggedIn", "UserRegistered", "UserLoggedOut"
    string? IpAddress,
    DateTime OccurredOnUtc);