using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Auth.UseCases;

public sealed record RegisterAccountCommand(
    string TrollNumber,
    string RestrictedPassword,
    string Password,
    string PasswordConfirmation);

public sealed class RegisterAccountUseCase(
    IUserRepository users,
    ITrollProfileGateway trollProfiles,
    IAccountPasswordHasher passwordHasher,
    IRestrictedPasswordProtector restrictedPasswordProtector,
    TimeProvider timeProvider)
{
    public async Task<UserAccount> ExecuteAsync(RegisterAccountCommand command, CancellationToken cancellationToken)
    {
        if (!PasswordConfirmation.Matches(command.Password, command.PasswordConfirmation))
        {
            throw new PasswordConfirmationMismatchException();
        }

        var trollNumber = TrollNumber.Parse(command.TrollNumber);
        var profile = await trollProfiles.GetProfileAsync(trollNumber.Value, command.RestrictedPassword, cancellationToken);

        var user = UserAccount.Register(
            Guid.NewGuid(),
            trollNumber,
            profile.Name,
            passwordHasher.HashPassword(command.Password),
            timeProvider.GetUtcNow().UtcDateTime);

        await users.CreateAsync(user, profile, restrictedPasswordProtector.Protect(command.RestrictedPassword), cancellationToken);
        return user;
    }
}
