namespace TrollIt.Domain.Groups;

/// <summary>
/// Aggregate root enforcing the membership and role rules of a troll group.
/// Holds a snapshot of the memberships loaded by the persistence layer.
/// </summary>
public sealed class TrollGroup
{
    private readonly Dictionary<Guid, TrollGroupRole> roles;
    private readonly Dictionary<Guid, GroupInvitation> invitations;
    private readonly List<IGroupDomainEvent> domainEvents = [];

    private TrollGroup(
        Guid id,
        string? name,
        IEnumerable<KeyValuePair<Guid, TrollGroupRole>> memberships,
        IEnumerable<GroupInvitation> invitations)
    {
        Id = id;
        Name = name;
        roles = new Dictionary<Guid, TrollGroupRole>(memberships);
        this.invitations = invitations.ToDictionary(invitation => invitation.Id);
    }

    /// <summary>Creates a new group owned by its creator.</summary>
    public static TrollGroup Create(Guid id, string name, Guid ownerUserId, DateTime createdAt)
    {
        var group = new TrollGroup(
            id,
            GroupName.Normalize(name),
            [new KeyValuePair<Guid, TrollGroupRole>(ownerUserId, TrollGroupRole.Owner)],
            []);
        group.domainEvents.Add(new GroupCreated(id, group.Name!, ownerUserId, createdAt));
        return group;
    }

    /// <summary>Rebuilds an existing group loaded by the persistence layer.</summary>
    public static TrollGroup Restore(
        Guid id,
        string name,
        IEnumerable<KeyValuePair<Guid, TrollGroupRole>> memberships,
        IEnumerable<GroupInvitation> invitations) =>
        new(id, name, memberships, invitations);

    /// <summary>Represents a group that does not exist.</summary>
    public static TrollGroup Absent(Guid id) =>
        new(id, null, [], []);

    public Guid Id { get; }

    /// <summary>Null when the group does not exist.</summary>
    public string? Name { get; private set; }

    public bool Exists => Name is not null;

    public IReadOnlyCollection<GroupInvitation> Invitations => invitations.Values;

    public IReadOnlyList<IGroupDomainEvent> DomainEvents => domainEvents;

    public void ClearDomainEvents() => domainEvents.Clear();

    public TrollGroupRole? RoleOf(Guid userId) =>
        roles.TryGetValue(userId, out var role) ? role : null;

    public void Rename(Guid actorUserId, string name)
    {
        if (!Exists)
        {
            throw new GroupNotFoundException();
        }

        if (RoleOf(actorUserId) != TrollGroupRole.Owner)
        {
            throw new GroupAccessDeniedException();
        }

        Name = GroupName.Normalize(name);
        domainEvents.Add(new GroupRenamed(Id, Name));
    }

    public void Delete(Guid actorUserId)
    {
        if (!Exists)
        {
            throw new GroupNotFoundException();
        }

        if (RoleOf(actorUserId) != TrollGroupRole.Owner)
        {
            throw new GroupAccessDeniedException();
        }

        domainEvents.Add(new GroupDeleted(Id));
    }

    public void EnsureCanManageInvitations(Guid actorUserId)
    {
        if (!Exists)
        {
            throw new GroupNotFoundException();
        }

        if (RoleOf(actorUserId) is not (TrollGroupRole.Owner or TrollGroupRole.Administrator))
        {
            throw new GroupAccessDeniedException();
        }
    }

    public void AddInvitation(Guid actorUserId, GroupInvitation invitation)
    {
        EnsureCanManageInvitations(actorUserId);
        invitations[invitation.Id] = invitation;
        domainEvents.Add(new GroupInvitationIssued(Id, invitation.Id, invitation.ExpiresAt));
    }

    /// <summary>
    /// Removes an invitation, whether it is still active or already expired. Unknown invitations are rejected.
    /// </summary>
    public void RevokeInvitation(Guid actorUserId, Guid invitationId)
    {
        EnsureCanManageInvitations(actorUserId);

        if (!invitations.Remove(invitationId))
        {
            throw new GroupInvitationNotFoundException();
        }

        domainEvents.Add(new GroupInvitationRevoked(Id, invitationId));
    }

    /// <summary>
    /// Adds the user as a member when the invitation is active. Joining twice is a no-op.
    /// </summary>
    public void Join(Guid userId, string inviteCodeHash, DateTime now)
    {
        if (!Exists)
        {
            throw new GroupNotFoundException();
        }

        var invitation = invitations.Values.FirstOrDefault(candidate => candidate.InviteCodeHash == inviteCodeHash);

        if (invitation is null || !invitation.IsActive(now))
        {
            throw new GroupInvitationNotFoundException();
        }

        if (roles.TryAdd(userId, TrollGroupRole.Member))
        {
            domainEvents.Add(new GroupMemberJoined(Id, userId));
        }
    }

    public void EnsureCanView(Guid viewerUserId)
    {
        if (RoleOf(viewerUserId) is null)
        {
            throw new GroupAccessDeniedException();
        }
    }

    public void RemoveMember(Guid actorUserId, Guid targetUserId)
    {
        var actorRole = RoleOf(actorUserId);
        var isSelf = actorUserId == targetUserId;

        if (!isSelf && actorRole is not (TrollGroupRole.Administrator or TrollGroupRole.Owner))
        {
            throw new GroupAccessDeniedException();
        }

        var targetRole = RoleOf(targetUserId) ?? throw new GroupMemberNotFoundException();

        if (targetRole == TrollGroupRole.Owner)
        {
            throw new GroupAccessDeniedException();
        }

        roles.Remove(targetUserId);
        domainEvents.Add(new GroupMemberRemoved(Id, targetUserId));
    }

    public void Leave(Guid userId) => RemoveMember(userId, userId);

    public void SetMemberRole(Guid actorUserId, Guid targetUserId, TrollGroupRole role)
    {
        if (role is not (TrollGroupRole.Member or TrollGroupRole.Administrator))
        {
            throw new GroupAccessDeniedException();
        }

        if (RoleOf(actorUserId) != TrollGroupRole.Owner)
        {
            throw new GroupAccessDeniedException();
        }

        var targetRole = RoleOf(targetUserId);
        if (targetRole is null or TrollGroupRole.Owner)
        {
            throw new GroupMemberNotFoundException();
        }

        roles[targetUserId] = role;
        domainEvents.Add(new GroupMemberRoleChanged(Id, targetUserId, role));
    }

    public void TransferOwnership(Guid actorUserId, Guid newOwnerUserId)
    {
        if (RoleOf(actorUserId) != TrollGroupRole.Owner || actorUserId == newOwnerUserId)
        {
            throw new GroupAccessDeniedException();
        }

        if (!roles.ContainsKey(newOwnerUserId))
        {
            throw new GroupMemberNotFoundException();
        }

        roles[actorUserId] = TrollGroupRole.Administrator;
        roles[newOwnerUserId] = TrollGroupRole.Owner;
        domainEvents.Add(new GroupOwnershipTransferred(Id, actorUserId, newOwnerUserId));
    }
}
