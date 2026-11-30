namespace TrollIt.Infrastructure.Groups;

public sealed record TrollGroup(Guid Id, string Name, DateTime CreatedAt, string Role);

public sealed record TrollGroupMember(Guid UserId, string DisplayName, string Role);

public sealed record TrollGroupProfile(Guid UserId, Profiles.TrollProfile Profile);

public sealed record TrollGroupInvitation(Guid Id, DateTime CreatedAt, DateTime ExpiresAt);

public sealed record CreatedTrollGroupInvitation(Guid Id, string InviteCode, DateTime ExpiresAt);

public sealed class GroupInvitationNotFoundException : Exception { }

public sealed class GroupAccessDeniedException : Exception { }

public sealed class GroupNotFoundException : Exception { }

public sealed class GroupMemberNotFoundException : Exception { }

public interface ITrollGroupRepository
{
    Task<IReadOnlyList<TrollGroup>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<TrollGroup> CreateAsync(Guid userId, string name, CancellationToken cancellationToken);

    Task JoinAsync(Guid userId, string inviteCode, CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollGroupProfile>> GetProfilesAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollGroupMember>> GetMembersAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken);

    Task<CreatedTrollGroupInvitation> CreateInvitationAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollGroupInvitation>> GetInvitationsAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken);

    Task DeleteInvitationAsync(
        Guid groupId,
        Guid invitationId,
        Guid userId,
        CancellationToken cancellationToken);

    Task RemoveMemberAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        CancellationToken cancellationToken);

    Task SetMemberRoleAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        string role,
        CancellationToken cancellationToken);

    Task RenameAsync(Guid groupId, Guid userId, string name, CancellationToken cancellationToken);

    Task DeleteAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task TransferOwnershipAsync(
        Guid groupId,
        Guid newOwnerUserId,
        Guid userId,
        CancellationToken cancellationToken);
}
