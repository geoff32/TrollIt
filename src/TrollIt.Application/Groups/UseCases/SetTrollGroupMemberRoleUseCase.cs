using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class SetTrollGroupMemberRoleUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="InvalidGroupRoleException">Only member or administrator can be assigned.</exception>
    public Task SetRoleAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        string role,
        CancellationToken cancellationToken)
    {
        if (!TryParseAssignableRole(role, out var assignedRole))
        {
            throw new InvalidGroupRoleException();
        }

        return groups.SetMemberRoleAsync(
            groupId,
            memberUserId,
            userId,
            assignedRole,
            cancellationToken);
    }

    private static bool TryParseAssignableRole(string value, out TrollGroupRole role)
    {
        switch (value)
        {
            case "member":
                role = TrollGroupRole.Member;
                return true;
            case "administrator":
                role = TrollGroupRole.Administrator;
                return true;
            default:
                role = TrollGroupRole.Owner;
                return false;
        }
    }
}
