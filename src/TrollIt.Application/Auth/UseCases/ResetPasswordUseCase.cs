using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Auth.UseCases;

public sealed record ResetPasswordCommand(
    string TrollNumber,
    string RestrictedPassword,
    string NewPassword,
    string PasswordConfirmation);

public sealed class ResetPasswordUseCase(
    IUserRepository users,
    ITrollProfileGateway trollProfiles,
    ITrollProfileStore trollProfileStore,
    IAccountPasswordHasher passwordHasher,
    IRestrictedPasswordProtector restrictedPasswordProtector)
{
    public async Task ExecuteAsync(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        if (!PasswordConfirmation.Matches(command.NewPassword, command.PasswordConfirmation))
        {
            throw new PasswordConfirmationMismatchException();
        }

        var trollNumber = TrollNumber.Parse(command.TrollNumber);
        var profile = await trollProfiles.GetProfileAsync(trollNumber.Value, command.RestrictedPassword, cancellationToken);

        var user = await users.FindByTrollNumberAsync(trollNumber, cancellationToken)
            ?? throw new AccountNotFoundException();

        var profileMissing = await trollProfileStore.GetByUserIdAsync(user.Id, cancellationToken) is null;
        if (profileMissing)
        {
            await trollProfileStore.SaveAsync(user.Id, profile, cancellationToken);
        }

        var resetUser = user.ResetPassword(
            passwordHasher.HashPassword(command.NewPassword),
            profileMissing ? profile.Name : null);
        if (!await users.UpdateAsync(
                resetUser,
                profileMissing,
                restrictedPasswordProtector.Protect(command.RestrictedPassword),
                cancellationToken))
        {
            throw new AccountNotFoundException();
        }
    }
}
