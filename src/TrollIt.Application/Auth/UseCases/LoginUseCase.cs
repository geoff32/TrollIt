using TrollIt.Application.Auth.Ports;
using TrollIt.Domain.Auth;

namespace TrollIt.Application.Auth.UseCases;

public sealed class LoginUseCase(IUserRepository users, IAccountPasswordHasher passwordHasher)
{
    public async Task<UserAccount> ExecuteAsync(
        string trollNumber,
        string password,
        CancellationToken cancellationToken)
    {
        var normalized = trollNumber?.Trim();
        var user = string.IsNullOrEmpty(normalized)
            ? null
            : await users.FindByTrollNumberAsync(TrollNumber.Parse(normalized), cancellationToken);
        if (user is null || !passwordHasher.PasswordMatches(user, password))
        {
            throw new AuthenticationFailedException();
        }

        return user;
    }
}
