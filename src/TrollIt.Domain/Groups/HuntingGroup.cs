using TrollIt.Domain;

namespace TrollIt.Domain.Groups;

public interface IHuntingGroupDomainEvent : IDomainEvent
{
    Guid HuntingGroupId { get; }

    Guid IDomainEvent.AggregateId => HuntingGroupId;
}

public sealed record HuntingGroupCreated(Guid HuntingGroupId, HuntingGroupType Type, Guid? SharingGroupId) : IHuntingGroupDomainEvent;

public sealed record HuntingGroupUpdated(Guid HuntingGroupId, string Name, Guid? SharingGroupId) : IHuntingGroupDomainEvent;

public sealed record HuntingGroupDeleted(Guid HuntingGroupId) : IHuntingGroupDomainEvent;

public enum HuntingGroupType
{
    Private,
    Shared
}

/// <summary>
/// Aggregate root for a set of trolls to hunt. A shared hunting group is linked to exactly one
/// sharing group; a private one belongs only to its creator and has no sharing group.
/// </summary>
public sealed class HuntingGroup
{
    private readonly HashSet<Guid> trollUserIds;
    private readonly List<IHuntingGroupDomainEvent> domainEvents = [];

    private HuntingGroup(
        Guid id,
        string name,
        Guid createdByUserId,
        DateTime createdAt,
        HuntingGroupType type,
        Guid? sharingGroupId,
        IEnumerable<Guid> trollUserIds)
    {
        Id = id;
        Name = name;
        CreatedByUserId = createdByUserId;
        CreatedAt = createdAt;
        Type = type;
        SharingGroupId = sharingGroupId;
        this.trollUserIds = new HashSet<Guid>(trollUserIds);
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public Guid CreatedByUserId { get; }

    public DateTime CreatedAt { get; }

    public HuntingGroupType Type { get; }

    public Guid? SharingGroupId { get; private set; }

    public IReadOnlyCollection<Guid> TrollUserIds => trollUserIds;

    public IReadOnlyList<IHuntingGroupDomainEvent> DomainEvents => domainEvents;

    public void ClearDomainEvents() => domainEvents.Clear();

    public static HuntingGroup Restore(
        Guid id,
        string name,
        Guid createdByUserId,
        DateTime createdAt,
        HuntingGroupType type,
        Guid? sharingGroupId,
        IEnumerable<Guid> trollUserIds) =>
        new(id, name, createdByUserId, createdAt, type, sharingGroupId, trollUserIds);

    public static HuntingGroup Create(
        Guid id,
        string name,
        Guid actorUserId,
        DateTime createdAt,
        Guid? sharingGroupId,
        IReadOnlyCollection<Guid> trollUserIds,
        GroupMembershipSnapshot memberships)
    {
        name = GroupName.Normalize(name);
        EnsureSelectionIsValid(sharingGroupId, trollUserIds);

        var type = sharingGroupId is null ? HuntingGroupType.Private : HuntingGroupType.Shared;
        if (type == HuntingGroupType.Private && trollUserIds.Contains(actorUserId))
        {
            throw new PrivateHuntingGroupCreatorException();
        }

        if (sharingGroupId is { } linkedGroupId && !memberships.IsManager(actorUserId, linkedGroupId))
        {
            throw new GroupAccessDeniedException();
        }

        EnsureTrollsAllowed(type, actorUserId, sharingGroupId, trollUserIds, memberships);

        var group = new HuntingGroup(id, name, actorUserId, createdAt, type, sharingGroupId, trollUserIds);
        group.domainEvents.Add(new HuntingGroupCreated(id, type, sharingGroupId));
        return group;
    }

    public void Update(
        Guid actorUserId,
        string name,
        Guid? newSharingGroupId,
        IReadOnlyCollection<Guid> newTrollUserIds,
        GroupMembershipSnapshot memberships)
    {
        var normalizedName = GroupName.Normalize(name);
        EnsureSelectionIsValid(newSharingGroupId, newTrollUserIds);

        if (SharingGroupId is { } currentGroupId && !memberships.IsManager(actorUserId, currentGroupId))
        {
            throw new GroupAccessDeniedException();
        }

        if (Type == HuntingGroupType.Private && CreatedByUserId != actorUserId)
        {
            throw new GroupAccessDeniedException();
        }

        if (Type == HuntingGroupType.Private && newSharingGroupId is not null)
        {
            throw new InvalidHuntingGroupException();
        }

        if (Type == HuntingGroupType.Shared && newSharingGroupId is null)
        {
            throw new InvalidHuntingGroupException();
        }

        if (Type == HuntingGroupType.Private && newTrollUserIds.Contains(actorUserId))
        {
            throw new PrivateHuntingGroupCreatorException();
        }

        if (newSharingGroupId is { } newGroupId && !memberships.IsManager(actorUserId, newGroupId))
        {
            throw new GroupAccessDeniedException();
        }

        EnsureTrollsAllowed(Type, actorUserId, newSharingGroupId, newTrollUserIds, memberships);

        Name = normalizedName;
        SharingGroupId = newSharingGroupId;
        trollUserIds.Clear();
        trollUserIds.UnionWith(newTrollUserIds);
        domainEvents.Add(new HuntingGroupUpdated(Id, Name, SharingGroupId));
    }

    public void Delete(Guid actorUserId, GroupMembershipSnapshot memberships)
    {
        if (SharingGroupId is { } groupId && !memberships.IsManager(actorUserId, groupId))
        {
            throw new GroupAccessDeniedException();
        }

        if (SharingGroupId is null && CreatedByUserId != actorUserId)
        {
            throw new GroupAccessDeniedException();
        }

        domainEvents.Add(new HuntingGroupDeleted(Id));
    }

    private static void EnsureSelectionIsValid(Guid? sharingGroupId, IReadOnlyCollection<Guid> trollUserIds)
    {
        if (sharingGroupId == Guid.Empty
            || trollUserIds.Any(id => id == Guid.Empty)
            || trollUserIds.Distinct().Count() != trollUserIds.Count)
        {
            throw new InvalidHuntingGroupSelectionException();
        }
    }

    private static void EnsureTrollsAllowed(
        HuntingGroupType type,
        Guid actorUserId,
        Guid? linkedSharingGroupId,
        IEnumerable<Guid> trollUserIds,
        GroupMembershipSnapshot memberships)
    {
        var actorGroups = memberships.GroupsOf(actorUserId).ToHashSet();

        foreach (var trollUserId in trollUserIds)
        {
            var allowed = type == HuntingGroupType.Shared
                ? linkedSharingGroupId is { } groupId && memberships.IsMember(trollUserId, groupId)
                : memberships.GroupsOf(trollUserId).Any(actorGroups.Contains);

            if (!allowed)
            {
                throw new InvalidHuntingGroupException();
            }
        }
    }
}
