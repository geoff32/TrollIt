using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class ManageTrollGroupUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.InvalidGroupNameException">The group name is invalid.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The actor is not the owner.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupNotFoundException">The group does not exist.</exception>
    public Task RenameAsync(Guid groupId, Guid userId, string name, CancellationToken cancellationToken) =>
        groups.RenameAsync(groupId, userId, name, cancellationToken);

    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The actor is not the owner.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupNotFoundException">The group does not exist.</exception>
    public Task DeleteAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        groups.DeleteAsync(groupId, userId, cancellationToken);
}
