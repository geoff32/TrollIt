using TrollIt.Domain.Groups;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class HuntingGroupEventTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid Troll = Guid.NewGuid();
    private static readonly Guid SharedGroup = Guid.NewGuid();

    private static GroupMembershipSnapshot Memberships() => new(
    [
        new GroupMembership(SharedGroup, Actor, TrollGroupRole.Owner),
        new GroupMembership(SharedGroup, Troll, TrollGroupRole.Member),
    ]);

    private static HuntingGroup CreatePrivate() =>
        HuntingGroup.Create(Guid.NewGuid(), "Chasse privée", Actor, DateTime.UtcNow,
            null, [Troll], Memberships());

    [Fact]
    public void Create_RaisesHuntingGroupCreated()
    {
        var group = CreatePrivate();

        var domainEvent = Assert.Single(group.DomainEvents);
        Assert.Equal(new HuntingGroupCreated(group.Id, HuntingGroupType.Private, null), domainEvent);
    }

    [Fact]
    public void Update_RaisesHuntingGroupUpdated()
    {
        var group = CreatePrivate();
        group.ClearDomainEvents();

        group.Update(Actor, "Renommée", null, [], Memberships());

        var domainEvent = Assert.Single(group.DomainEvents);
        Assert.Equal(new HuntingGroupUpdated(group.Id, "Renommée", null), domainEvent);
    }

    [Fact]
    public void Delete_RaisesHuntingGroupDeleted()
    {
        var group = CreatePrivate();
        group.ClearDomainEvents();

        group.Delete(Actor, Memberships());

        Assert.Equal(new HuntingGroupDeleted(group.Id), Assert.Single(group.DomainEvents));
    }

    [Fact]
    public void Update_Rejected_RaisesNoEvent()
    {
        var group = CreatePrivate();
        group.ClearDomainEvents();

        Assert.Throws<GroupAccessDeniedException>(() =>
            group.Update(Troll, "Piratée", null, [], Memberships()));

        Assert.Empty(group.DomainEvents);
    }

    [Fact]
    public void ClearDomainEvents_EmptiesEvents()
    {
        var group = CreatePrivate();

        group.ClearDomainEvents();

        Assert.Empty(group.DomainEvents);
    }
}
