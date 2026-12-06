namespace TrollIt.Domain.Groups;

public sealed record GroupMembership(Guid GroupId, Guid UserId, TrollGroupRole Role);

/// <summary>
/// Read-only view of the troll group memberships relevant to a decision, loaded by the persistence layer.
/// </summary>
public sealed class GroupMembershipSnapshot(IEnumerable<GroupMembership> memberships)
{
    private readonly IReadOnlyList<GroupMembership> items = memberships.ToArray();

    public bool IsManager(Guid userId, Guid groupId) =>
        items.Any(item =>
            item.UserId == userId
            && item.GroupId == groupId
            && item.Role is TrollGroupRole.Owner or TrollGroupRole.Administrator);

    public bool IsMember(Guid userId, Guid groupId) =>
        items.Any(item => item.UserId == userId && item.GroupId == groupId);

    public IEnumerable<Guid> GroupsOf(Guid userId) =>
        items.Where(item => item.UserId == userId).Select(item => item.GroupId);
}
