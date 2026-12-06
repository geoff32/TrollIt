using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class JoinTrollGroupUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="GroupInvitationNotFoundException">The invitation code does not match any group.</exception>
    public async Task JoinAsync(Guid userId, string inviteCode, CancellationToken cancellationToken)
    {
        var groupId = await groups.FindGroupIdByInviteCodeAsync(inviteCode, cancellationToken)
            ?? throw new GroupInvitationNotFoundException();

        await groups.JoinAsync(groupId, userId, inviteCode, cancellationToken);
    }
}
