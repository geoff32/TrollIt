using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class GetTrollGroupFavoriteUseCase(ITrollGroupRepository groups)
{
    public Task<TrollGroupFavorite?> GetAsync(Guid userId, CancellationToken cancellationToken) =>
        groups.GetFavoriteAsync(userId, cancellationToken);
}
