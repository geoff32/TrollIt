namespace TrollIt.Domain;

/// <summary>A business occurrence raised by an aggregate once its state change is valid.</summary>
public interface IDomainEvent
{
    Guid AggregateId { get; }
}
