using TrollIt.Domain;

namespace TrollIt.Application.Groups.Ports;

/// <summary>Publishes domain events once the state change they describe has been committed.</summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken);
}
