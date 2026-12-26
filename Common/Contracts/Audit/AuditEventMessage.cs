using System.Globalization;

namespace Common.Contracts.Audit;

public sealed record AuditEventMessage(
    Guid EventId,
    Guid UserId,
    string Action, // e.g. "UserLoggedIn", "UserRegistered", "UserLoggedOut"
    string? IpAddress,
    DateTime OccurredOnUtc)
{
    public string LocalTimeFormatted => OccurredOnUtc.ToLocalTime()
        .ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.CurrentCulture);
}