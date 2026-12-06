using TrollIt.Application.Auth;
using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.UseCases;

public sealed class RefreshSharedTrollViewUseCase(
    SharedProfileOwnerLocator sharedOwners,
    IRestrictedPasswordProtector restrictedPasswordProtector,
    IRestrictedPasswordStore restrictedPasswordStore,
    ITrollViewService trollViews,
    ITrollViewRepository viewRepository)
{
    /// <exception cref="ProfileSharingDeniedException">The troll does not share its profile with the viewer's groups.</exception>
    public async Task<TrollView> RefreshAsync(int trollId, Guid viewerUserId, CancellationToken cancellationToken)
    {
        var owner = await sharedOwners.FindSharedOwnerAsync(trollId, viewerUserId, cancellationToken)
            ?? throw new ProfileSharingDeniedException();

        var protectedValue = await restrictedPasswordStore.FindProtectedAsync(owner.Id, cancellationToken)
            ?? throw new AccountNotFoundException();
        var restrictedPassword = restrictedPasswordProtector.Unprotect(protectedValue);
        var refreshed = await trollViews.GetViewAsync(owner.TrollNumber.Value, restrictedPassword, cancellationToken);
        await viewRepository.SaveAsync(owner.Id, refreshed, cancellationToken);
        return refreshed;
    }
}
