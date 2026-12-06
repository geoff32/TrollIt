using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.Ports;

public interface ITrollGroupRepository
{
    Task<IReadOnlyList<TrollGroupSummary>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<TrollGroupFavorite?> GetFavoriteAsync(Guid userId, CancellationToken cancellationToken);

    Task<GroupMembershipSnapshot> GetMembershipsAsync(Guid userId, CancellationToken cancellationToken);

    Task SetFavoriteAsync(
        Guid userId,
        string? type,
        Guid? id,
        CancellationToken cancellationToken);

    Task<TrollGroupSummary> CreateAsync(Guid userId, string name, CancellationToken cancellationToken);

    Task<Guid?> FindGroupIdByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken);

    Task JoinAsync(Guid groupId, Guid userId, string inviteCode, CancellationToken cancellationToken);

    Task<IReadOnlyList<IReadOnlyCollection<Guid>>> GetViewerGroupMembersAsync(
        Guid viewerUserId,
        CancellationToken cancellationToken);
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

    Task LeaveAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task SetMemberRoleAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        TrollGroupRole role,
        CancellationToken cancellationToken);

    Task RenameAsync(Guid groupId, Guid userId, string name, CancellationToken cancellationToken);

    Task DeleteAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task TransferOwnershipAsync(
        Guid groupId,
        Guid newOwnerUserId,
        Guid userId,
        CancellationToken cancellationToken);
}
