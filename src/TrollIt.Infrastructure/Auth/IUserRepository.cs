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
    Task<UserRecord> ImportAsync(UserRecord user, CancellationToken cancellationToken);
    Task<bool> UpdatePasswordAsync(
        Guid userId,
        string passwordHash,
        string restrictedPasswordProtected,
        string? displayName,
        CancellationToken cancellationToken);
}
