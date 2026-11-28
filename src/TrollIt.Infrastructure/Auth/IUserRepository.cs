namespace TrollIt.Infrastructure.Auth;

public interface IUserRepository
{
    Task<UserRecord?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task CreateAsync(UserRecord user, string normalizedEmail, CancellationToken cancellationToken);
}
