namespace TrollIt.Infrastructure.Auth;

public sealed record UserRecord(
    Guid Id,
    string TrollNumber,
    string DisplayName,
    string PasswordHash,
    string RestrictedPasswordProtected,
    DateTime CreatedAt);
