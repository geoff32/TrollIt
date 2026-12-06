using TrollIt.Application.Groups.Ports;

namespace TrollIt.Application.Groups.UseCases;

public sealed class DeleteTrollHuntingGroupUseCase(ITrollHuntingGroupRepository huntingGroups)
{
    /// <exception cref="TrollIt.Domain.Groups.GroupNotFoundException">The hunting group does not exist.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The user cannot delete the hunting group.</exception>
    public Task DeleteAsync(Guid huntingGroupId, Guid userId, CancellationToken cancellationToken) =>
        huntingGroups.ExecuteInTransactionAsync(async writer =>
        {
            var group = await writer.RequireAsync(huntingGroupId, cancellationToken);
            var memberships = await writer.LoadMembershipsAsync(userId, [], cancellationToken);
            group.Delete(userId, memberships);
            await writer.RemoveAsync(group, cancellationToken);
        }, cancellationToken);
}
