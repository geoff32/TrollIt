namespace TrollIt.Infrastructure.Auth;

public sealed record UserRecord(
    Guid Id,
    string Email,
    string DisplayName,
    string PasswordHash,
    DateTime CreatedAt);
