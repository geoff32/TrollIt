using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class GetTrollGroupMembersUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The viewer is not a member of the group.</exception>
    public Task<IReadOnlyList<TrollGroupMember>> GetAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken) =>
        groups.GetMembersAsync(groupId, viewerUserId, cancellationToken);
}
