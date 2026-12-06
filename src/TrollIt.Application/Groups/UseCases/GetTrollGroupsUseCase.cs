using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class GetTrollGroupsUseCase(ITrollGroupRepository groups)
{
    public Task<IReadOnlyList<TrollGroupSummary>> GetForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        groups.GetForUserAsync(userId, cancellationToken);
}
