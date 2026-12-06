using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class SetTrollGroupFavoriteUseCase(
    ITrollGroupRepository groups,
    ITrollHuntingGroupRepository huntingGroups)
{
    /// <exception cref="InvalidGroupFavoriteTypeException">The favorite type is not supported.</exception>
    /// <exception cref="GroupAccessDeniedException">The user cannot favorite this target.</exception>
    public async Task SetAsync(Guid userId, string type, Guid id, CancellationToken cancellationToken)
    {
        if (!GroupFavoriteTypes.IsSupported(type))
        {
            throw new InvalidGroupFavoriteTypeException();
        }

        var memberships = await groups.GetMembershipsAsync(userId, cancellationToken);
        var allowed = type == GroupFavoriteTypes.Group
            ? GroupFavoriteRules.CanFavoriteGroup(userId, id, memberships)
            : await IsHuntingGroupFavoritableAsync(userId, type, id, memberships, cancellationToken);

        if (!allowed)
        {
            throw new GroupAccessDeniedException();
        }

        await groups.SetFavoriteAsync(userId, type, id, cancellationToken);
    }

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken) =>
        groups.SetFavoriteAsync(userId, null, null, cancellationToken);

    private async Task<bool> IsHuntingGroupFavoritableAsync(
        Guid userId,
        string type,
        Guid huntingGroupId,
        GroupMembershipSnapshot memberships,
        CancellationToken cancellationToken)
    {
        var huntingGroup = await huntingGroups.FindAsync(huntingGroupId, cancellationToken);
        return huntingGroup is not null &&
            GroupFavoriteRules.CanFavoriteHuntingGroup(type, huntingGroup, userId, memberships);
    }
}
