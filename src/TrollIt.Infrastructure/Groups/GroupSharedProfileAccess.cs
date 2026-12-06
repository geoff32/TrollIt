using TrollIt.Application.Groups.Ports;
using TrollIt.Application.Profiles.Ports;

namespace TrollIt.Infrastructure.Groups;

public sealed class GroupSharedProfileAccess(ITrollGroupRepository groups) : ISharedProfileAccess
{
    public Task<IReadOnlyList<IReadOnlyCollection<Guid>>> GetViewerGroupMembersAsync(
        Guid viewerUserId,
        CancellationToken cancellationToken) =>
        groups.GetViewerGroupMembersAsync(viewerUserId, cancellationToken);
}
