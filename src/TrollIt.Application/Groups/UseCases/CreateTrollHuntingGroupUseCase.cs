using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class CreateTrollHuntingGroupUseCase(ITrollHuntingGroupRepository huntingGroups, TimeProvider timeProvider)
{
    /// <exception cref="InvalidHuntingGroupSelectionException">The group or troll selection is missing.</exception>
    public async Task<Guid> CreateAsync(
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

        var id = Guid.NewGuid();
        var createdAt = timeProvider.GetUtcNow().UtcDateTime;

        await huntingGroups.ExecuteInTransactionAsync(async writer =>
        {
            var memberships = await writer.LoadMembershipsAsync(userId, trollUserIds, cancellationToken);
            var group = HuntingGroup.Create(id, name, userId, createdAt, sharingGroupId, trollUserIds, memberships);
            await writer.AddAsync(group, cancellationToken);
        }, cancellationToken);

        return id;
    }
}
