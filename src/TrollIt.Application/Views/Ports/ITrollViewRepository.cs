using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.Ports;

public interface ITrollViewRepository
{
    Task<TrollView?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveAsync(Guid userId, TrollView view, CancellationToken cancellationToken);
}
