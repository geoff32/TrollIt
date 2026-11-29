using TrollIt.Infrastructure.Profiles;

namespace TrollIt.Infrastructure.Auth;

public interface IUserRepository
{
    Task<UserRecord?> FindByTrollNumberAsync(string normalizedTrollNumber, CancellationToken cancellationToken);
    Task CreateAsync(
        UserRecord user,
        string normalizedTrollNumber,
        TrollProfile profile,
        CancellationToken cancellationToken);
}
