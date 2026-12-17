namespace Auth.Domain.Primitives;

public interface IDomainEvent
{
    DateTime OccurredOnUtc { get; }
}