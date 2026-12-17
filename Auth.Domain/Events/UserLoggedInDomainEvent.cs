using Auth.Domain.Primitives;

namespace Auth.Domain.Events;

public sealed record UserLoggedInDomainEvent(
    Guid UserId,
    string IpAddress,
    DateTime OccurredOnUtc) : IDomainEvent;