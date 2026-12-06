using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class ManageTrollGroupMembershipUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The actor cannot remove this member.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupMemberNotFoundException">The member does not exist.</exception>
    public Task RemoveMemberAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        groups.RemoveMemberAsync(groupId, memberUserId, userId, cancellationToken);

    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The owner cannot leave the group.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupMemberNotFoundException">The user is not a member.</exception>
    public Task LeaveAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        groups.LeaveAsync(groupId, userId, cancellationToken);

    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The actor is not the owner.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupMemberNotFoundException">The new owner is not a member.</exception>
    public Task TransferOwnershipAsync(
        Guid groupId,
        Guid newOwnerUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        groups.TransferOwnershipAsync(groupId, newOwnerUserId, userId, cancellationToken);
}
