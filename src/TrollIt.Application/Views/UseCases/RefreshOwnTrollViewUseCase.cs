using TrollIt.Application.Auth;
using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.UseCases;

public sealed class RefreshOwnTrollViewUseCase(
    IUserRepository users,
    IRestrictedPasswordProtector restrictedPasswordProtector,
    IRestrictedPasswordStore restrictedPasswordStore,
    ITrollViewService trollViews,
    ITrollViewRepository viewRepository)
{
    /// <summary>Returns null when the authenticated user does not match the troll number.</summary>
    public async Task<TrollView?> RefreshAsync(
        Guid userId,
        string trollNumber,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByTrollNumberAsync(TrollNumber.Parse(trollNumber), cancellationToken);
        if (user is null || user.Id != userId)
        {
            return null;
        }

        var protectedValue = await restrictedPasswordStore.FindProtectedAsync(user.Id, cancellationToken)
            ?? throw new AccountNotFoundException();
        var restrictedPassword = restrictedPasswordProtector.Unprotect(protectedValue);
        var refreshed = await trollViews.GetViewAsync(user.TrollNumber.Value, restrictedPassword, cancellationToken);
        await viewRepository.SaveAsync(userId, refreshed, cancellationToken);
        return refreshed;
    }
}
