using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.Ports;

public interface ITrollViewService
{
    Task<TrollView> GetViewAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);
}
