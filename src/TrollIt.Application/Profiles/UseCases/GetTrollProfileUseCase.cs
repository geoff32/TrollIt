using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Profiles.UseCases;

public sealed class GetTrollProfileUseCase(ITrollProfileStore profiles)
{
    public Task<TrollProfile?> ExecuteAsync(Guid userId, CancellationToken cancellationToken) =>
        profiles.GetByUserIdAsync(userId, cancellationToken);
}
