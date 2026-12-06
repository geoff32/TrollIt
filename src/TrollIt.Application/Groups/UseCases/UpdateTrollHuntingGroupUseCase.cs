using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class UpdateTrollHuntingGroupUseCase(ITrollHuntingGroupRepository huntingGroups)
{
    /// <exception cref="InvalidHuntingGroupSelectionException">The group or troll selection is missing.</exception>
    public Task UpdateAsync(
        Guid huntingGroupId,
        Guid userId,
        string name,
        Guid? sharingGroupId,
        IReadOnlyList<Guid> trollUserIds,
        CancellationToken cancellationToken)
    {
        if (trollUserIds is null)
        {
            throw new InvalidHuntingGroupSelectionException();
        }

        return huntingGroups.ExecuteInTransactionAsync(async writer =>
        {
            var group = await writer.RequireAsync(huntingGroupId, cancellationToken);
            var memberships = await writer.LoadMembershipsAsync(userId, trollUserIds, cancellationToken);
            group.Update(userId, name, sharingGroupId, trollUserIds, memberships);
            await writer.SaveAsync(group, cancellationToken);
        }, cancellationToken);
    }
}
