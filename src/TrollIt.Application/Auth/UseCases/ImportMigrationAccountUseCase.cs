using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Auth.UseCases;

public sealed record ImportMigrationAccountCommand(
    string TrollNumber,
    string? RestrictedPassword,
    string Password,
    string PasswordConfirmation);

/// <param name="ProfileAvailable">Null when the account already existed and was not imported.</param>
public sealed record ImportMigrationAccountResult(UserAccount User, bool AccountExisting, bool? ProfileAvailable);

public sealed class ImportMigrationAccountUseCase(
    IUserRepository users,
    ITrollProfileGateway trollProfiles,
    ITrollProfileStore trollProfileStore,
    IAccountPasswordHasher passwordHasher,
    IRestrictedPasswordProtector restrictedPasswordProtector,
    TimeProvider timeProvider)
{
    public async Task<ImportMigrationAccountResult> ExecuteAsync(
        ImportMigrationAccountCommand command,
        CancellationToken cancellationToken)
    {
        if (!PasswordConfirmation.Matches(command.Password, command.PasswordConfirmation))
        {
            throw new PasswordConfirmationMismatchException();
        }

        var trollNumber = TrollNumber.Parse(command.TrollNumber);
        var existingUser = await users.FindByTrollNumberAsync(trollNumber, cancellationToken);
        if (existingUser is not null)
        {
            return new ImportMigrationAccountResult(existingUser, AccountExisting: true, ProfileAvailable: null);
        }

        var restrictedPassword = command.RestrictedPassword ?? string.Empty;
        TrollProfile? profile;
        try
        {
            if (string.IsNullOrEmpty(restrictedPassword))
            {
                throw new InvalidTrollCredentialsException();
            }

            profile = await trollProfiles.GetProfileAsync(trollNumber.Value, restrictedPassword, cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            profile = null;
        }

        var user = UserAccount.Register(
            Guid.NewGuid(),
            trollNumber,
            profile?.Name,
            passwordHasher.HashPassword(command.Password),
            timeProvider.GetUtcNow().UtcDateTime);
        var imported = await users.ImportAsync(user, restrictedPasswordProtector.Protect(restrictedPassword), cancellationToken);

        if (imported.Created && profile is not null)
        {
            await trollProfileStore.SaveAsync(imported.User.Id, profile, cancellationToken);
        }

        return new ImportMigrationAccountResult(
            imported.User,
            AccountExisting: !imported.Created,
            ProfileAvailable: imported.Created ? profile is not null : null);
    }
}
