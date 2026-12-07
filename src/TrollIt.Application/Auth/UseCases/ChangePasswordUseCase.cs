using TrollIt.Application.Auth.Ports;
using TrollIt.Domain.Auth;

namespace TrollIt.Application.Auth.UseCases;

public sealed record ChangePasswordCommand(
    string CurrentPassword,
    string NewPassword,
    string PasswordConfirmation);

public sealed class ChangePasswordUseCase(IUserRepository users, IAccountPasswordHasher passwordHasher)
{
    public async Task ExecuteAsync(
        Guid userId,
        string trollNumber,
        ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        if (!PasswordConfirmation.Matches(command.NewPassword, command.PasswordConfirmation))
        {
            throw new PasswordConfirmationMismatchException();
        }

        var user = await CurrentAccount.RequireAsync(users, userId, trollNumber, cancellationToken);
        var changedUser = user.ChangePassword(
            () => passwordHasher.PasswordMatches(user, command.CurrentPassword),
            passwordHasher.HashPassword(command.NewPassword));

        if (!await users.UpdateAsync(changedUser, false, null, cancellationToken))
        {
            throw new AccountNotFoundException();
        }
    }
}

internal static class CurrentAccount
{
    public static async Task<UserAccount> RequireAsync(
        IUserRepository users,
        Guid userId,
        string trollNumber,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByTrollNumberAsync(TrollNumber.Parse(trollNumber), cancellationToken);
        return user?.Id == userId ? user : throw new AccountNotFoundException();
    }
}
