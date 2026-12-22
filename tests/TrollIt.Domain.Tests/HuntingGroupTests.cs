using TrollIt.Domain.Groups;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class HuntingGroupTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid Troll = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();
    private static readonly Guid SharedGroup = Guid.NewGuid();
    private static readonly Guid OtherGroup = Guid.NewGuid();

    private static GroupMembershipSnapshot Memberships() => new(
    [
        new GroupMembership(SharedGroup, Actor, TrollGroupRole.Owner),
        new GroupMembership(SharedGroup, Troll, TrollGroupRole.Member),
        new GroupMembership(OtherGroup, Stranger, TrollGroupRole.Owner),
    ]);

    private static HuntingGroup CreatePrivate(IReadOnlyCollection<Guid> trolls, Guid? actor = null) =>
        HuntingGroup.Create(Guid.NewGuid(), "Chasse privée", actor ?? Actor, DateTime.UtcNow,
            null, trolls, Memberships());

    [Fact]
    public void Create_PrivateGroup_WithTrollSharingAGroupWithActor_Succeeds()
    {
        var group = CreatePrivate([Troll]);

        Assert.Equal(HuntingGroupType.Private, group.Type);
        Assert.Equal(Actor, group.CreatedByUserId);
    }

    [Fact]
    public void Create_PrivateGroup_WithTrollNotSharingAnyGroup_IsRejected() =>
        Assert.Throws<InvalidHuntingGroupException>(() => CreatePrivate([Stranger]));

    [Fact]
    public void Create_PrivateGroup_IncludingActor_IsRejected() =>
        Assert.Throws<PrivateHuntingGroupCreatorException>(() => CreatePrivate([Actor]));

    [Fact]
    public void Create_SharedGroup_ByManager_Succeeds()
    {
        var group = HuntingGroup.Create(Guid.NewGuid(), "Chasse partagée", Actor, DateTime.UtcNow,
            SharedGroup, [Troll], Memberships());

        Assert.Equal(HuntingGroupType.Shared, group.Type);
        Assert.Equal(SharedGroup, group.SharingGroupId);
    }

    [Fact]
    public void Create_SharedGroup_ByMemberWithoutManagerRole_IsDenied() =>
        Assert.Throws<GroupAccessDeniedException>(() =>
            HuntingGroup.Create(Guid.NewGuid(), "Chasse partagée", Troll, DateTime.UtcNow,
                SharedGroup, [Troll], Memberships()));

    [Fact]
    public void Create_WithInvalidName_IsRejected() =>
        Assert.Throws<InvalidGroupNameException>(() =>
            HuntingGroup.Create(Guid.NewGuid(), "x", Actor, DateTime.UtcNow, null, [Troll], Memberships()));

    [Fact]
    public void Delete_PrivateGroup_ByCreator_Succeeds()
    {
        var group = CreatePrivate([Troll]);

        group.Delete(Actor, Memberships());

        var domainEvent = group.DomainEvents[^1];
        Assert.IsType<HuntingGroupDeleted>(domainEvent);
    }

    [Fact]
    public void Delete_PrivateGroup_ByAnotherUser_IsDenied()
    {
        var group = CreatePrivate([Troll]);

        Assert.Throws<GroupAccessDeniedException>(() => group.Delete(Troll, Memberships()));
    }
}
