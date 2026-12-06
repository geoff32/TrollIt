using TrollIt.Application.Auth.Ports;
using TrollIt.Domain.Auth;

namespace TrollIt.Application.Profiles;

public sealed class TrollProfileOwnerResolver(IUserRepository users, SharedProfileOwnerLocator sharedOwners)
{
    public async Task<UserAccount> ResolveAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int? trollId,
        CancellationToken cancellationToken)
    {
        if (trollId is null || string.Equals(trollId.Value.ToString(), viewerTrollNumber, StringComparison.Ordinal))
        {
            var ownUser = await users.FindByTrollNumberAsync(TrollNumber.Parse(viewerTrollNumber), cancellationToken);
            if (ownUser is null || ownUser.Id != viewerUserId)
            {
                throw new ProfileOwnerNotFoundException();
            }

            return ownUser;
        }

        return await sharedOwners.FindSharedOwnerAsync(trollId.Value, viewerUserId, cancellationToken)
            ?? throw new ProfileSharingDeniedException();
    }
}
