using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.Ports;

public interface ITrollHuntingGroupRepository
{
    Task<IReadOnlyList<TrollHuntingGroup>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="work"/> in a single transaction. Changes made through the writer are committed
    /// together, then the domain events of the touched aggregates are dispatched.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<IHuntingGroupWriter, Task> work, CancellationToken cancellationToken);

    Task<HuntingGroup?> FindAsync(Guid huntingGroupId, CancellationToken cancellationToken);
}
