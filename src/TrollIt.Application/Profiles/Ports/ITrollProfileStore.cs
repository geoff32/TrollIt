using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Profiles.Ports;

public interface ITrollProfileStore
{
    Task<TrollProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveAsync(Guid userId, TrollProfile profile, CancellationToken cancellationToken);
}
