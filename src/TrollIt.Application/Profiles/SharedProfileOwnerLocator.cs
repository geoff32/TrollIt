using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Profiles;

public sealed class SharedProfileOwnerLocator(IUserRepository users, ISharedProfileAccess sharedProfiles)
{
    /// <summary>Returns the troll's owner when the viewer shares a group with them; otherwise null.</summary>
    public async Task<UserAccount?> FindSharedOwnerAsync(
        int trollId,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        var owner = await users.FindByTrollNumberAsync(TrollNumber.FromMountyHallTrollId(trollId), cancellationToken);
        if (owner is null)
        {
            return null;
        }

        var viewerGroupMembers = await sharedProfiles.GetViewerGroupMembersAsync(viewerUserId, cancellationToken);
        return ProfileSharingRules.IsSharedWith(owner.Id, viewerGroupMembers) ? owner : null;
    }
}
