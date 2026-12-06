using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class GetTrollGroupProfilesUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The viewer is not a member of the group.</exception>
    public Task<IReadOnlyList<TrollGroupProfile>> GetAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken) =>
        groups.GetProfilesAsync(groupId, viewerUserId, cancellationToken);
}
