namespace TrollIt.Domain.Groups;

public static class GroupFavoriteRules
{
    public static bool CanFavoriteGroup(Guid userId, Guid groupId, GroupMembershipSnapshot memberships) =>
        memberships.IsMember(userId, groupId);

    public static bool CanFavoriteHuntingGroup(
        string type,
        HuntingGroup huntingGroup,
        Guid userId,
        GroupMembershipSnapshot memberships) =>
        type switch
        {
            GroupFavoriteTypes.SharedHuntingGroup =>
                huntingGroup.Type == HuntingGroupType.Shared &&
                huntingGroup.SharingGroupId is { } groupId && memberships.IsMember(userId, groupId),
            GroupFavoriteTypes.PrivateHuntingGroup =>
                huntingGroup.Type == HuntingGroupType.Private && huntingGroup.CreatedByUserId == userId,
            _ => false
        };
}
