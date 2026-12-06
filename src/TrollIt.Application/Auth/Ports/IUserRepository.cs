using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Auth.Ports;

public interface IUserRepository
{
    Task<UserAccount?> FindByTrollNumberAsync(TrollNumber trollNumber, CancellationToken cancellationToken);
    Task CreateAsync(UserAccount user, TrollProfile profile, string restrictedPasswordProtected, CancellationToken cancellationToken);
    Task<ImportUserResult> ImportAsync(UserAccount user, string restrictedPasswordProtected, CancellationToken cancellationToken);
    /// <param name="restrictedPasswordProtected">New protected restricted password, or null to keep the stored one.</param>
    Task<bool> UpdateAsync(UserAccount user, bool updateDisplayName, string? restrictedPasswordProtected, CancellationToken cancellationToken);
}

/// <summary>Reads the protected restricted password, which is kept outside the account aggregate.</summary>
public interface IRestrictedPasswordStore
{
    Task<string?> FindProtectedAsync(Guid userId, CancellationToken cancellationToken);
}

/// <param name="Created">False when an account with the same troll number already existed; the stored account is returned.</param>
public sealed record ImportUserResult(UserAccount User, bool Created);
