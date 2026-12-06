using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.UseCases;

public sealed class GetOwnTrollViewUseCase(ITrollViewRepository views)
{
    public Task<TrollView?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        views.GetByUserIdAsync(userId, cancellationToken);
}
