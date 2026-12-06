using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;

namespace TrollIt.Application.Auth.UseCases;

public sealed class UpdateRestrictedPasswordUseCase(
    IUserRepository users,
    ITrollProfileGateway trollProfiles,
    IRestrictedPasswordProtector restrictedPasswordProtector)
{
    public async Task ExecuteAsync(
        Guid userId,
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        var user = await CurrentAccount.RequireAsync(users, userId, trollNumber, cancellationToken);
        await trollProfiles.GetProfileAsync(user.TrollNumber.Value, restrictedPassword, cancellationToken);

        if (!await users.UpdateAsync(user, false, restrictedPasswordProtector.Protect(restrictedPassword), cancellationToken))
        {
            throw new AccountNotFoundException();
        }
    }
}
