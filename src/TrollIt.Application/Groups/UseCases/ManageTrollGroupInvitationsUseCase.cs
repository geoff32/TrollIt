using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class ManageTrollGroupInvitationsUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The user cannot manage invitations.</exception>
    public Task<IReadOnlyList<TrollGroupInvitation>> GetAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken) =>
        groups.GetInvitationsAsync(groupId, userId, cancellationToken);

    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The user cannot manage invitations.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupNotFoundException">The group does not exist.</exception>
    public Task<CreatedTrollGroupInvitation> CreateAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken) =>
        groups.CreateInvitationAsync(groupId, userId, cancellationToken);

    /// <exception cref="TrollIt.Domain.Groups.GroupAccessDeniedException">The user cannot manage invitations.</exception>
    /// <exception cref="TrollIt.Domain.Groups.GroupInvitationNotFoundException">The invitation does not exist.</exception>
    public Task DeleteAsync(
        Guid groupId,
        Guid invitationId,
        Guid userId,
        CancellationToken cancellationToken) =>
        groups.DeleteInvitationAsync(groupId, invitationId, userId, cancellationToken);
}
