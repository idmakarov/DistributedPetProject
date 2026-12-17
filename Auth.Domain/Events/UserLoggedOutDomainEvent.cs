using Auth.Domain.Primitives;

namespace Auth.Domain.Events;

public sealed record UserLoggedOutDomainEvent(
    Guid UserId,
    DateTime OccurredOnUtc) : IDomainEvent;