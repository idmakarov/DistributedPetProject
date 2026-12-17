using Auth.Domain.Primitives;

namespace Auth.Domain.Events;

public sealed record UserRegisteredDomainEvent(
    Guid UserId,
    string Username,
    DateTime OccurredOnUtc) : IDomainEvent;