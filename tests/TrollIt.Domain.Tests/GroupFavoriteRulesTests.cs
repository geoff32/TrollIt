using TrollIt.Domain.Groups;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class GroupFavoriteRulesTests
{
    private static readonly Guid Member = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();
    private static readonly Guid SharedGroup = Guid.NewGuid();

    private static readonly GroupMembershipSnapshot Memberships = new(
    [
        new GroupMembership(SharedGroup, Member, TrollGroupRole.Member),
    ]);

    [Fact]
    public void CanFavoriteGroup_Member_IsAllowed() =>
        Assert.True(GroupFavoriteRules.CanFavoriteGroup(Member, SharedGroup, Memberships));

    [Fact]
    public void CanFavoriteGroup_Stranger_IsDenied() =>
        Assert.False(GroupFavoriteRules.CanFavoriteGroup(Stranger, SharedGroup, Memberships));

    [Fact]
    public void CanFavoriteHuntingGroup_SharedLinkedMember_IsAllowed()
    {
        var group = HuntingGroup.Restore(Guid.NewGuid(), "Chasse", Stranger, DateTime.UtcNow,
            HuntingGroupType.Shared, SharedGroup, []);

        Assert.True(GroupFavoriteRules.CanFavoriteHuntingGroup(
            GroupFavoriteTypes.SharedHuntingGroup, group, Member, Memberships));
    }

    [Fact]
    public void CanFavoriteHuntingGroup_SharedNotLinked_IsDenied()
    {
        var group = HuntingGroup.Restore(Guid.NewGuid(), "Chasse", Stranger, DateTime.UtcNow,
            HuntingGroupType.Shared, null, []);

        Assert.False(GroupFavoriteRules.CanFavoriteHuntingGroup(
            GroupFavoriteTypes.SharedHuntingGroup, group, Member, Memberships));
    }

    [Fact]
    public void CanFavoriteHuntingGroup_PrivateCreator_IsAllowedAndOthersDenied()
    {
        var group = HuntingGroup.Restore(Guid.NewGuid(), "Privée", Member, DateTime.UtcNow,
            HuntingGroupType.Private, null, []);

        Assert.True(GroupFavoriteRules.CanFavoriteHuntingGroup(
            GroupFavoriteTypes.PrivateHuntingGroup, group, Member, Memberships));
        Assert.False(GroupFavoriteRules.CanFavoriteHuntingGroup(
            GroupFavoriteTypes.PrivateHuntingGroup, group, Stranger, Memberships));
    }
}
