using Auth.Domain.Primitives;

namespace Auth.Domain.Events;

public sealed record TokenRefreshedDomainEvent(
    Guid UserId,
    string IpAddress,
    DateTime OccurredOnUtc) : IDomainEvent;