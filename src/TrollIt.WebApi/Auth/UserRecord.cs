namespace TrollIt.WebApi.Auth;

public sealed record UserRecord(
    Guid Id,
    string Email,
    string DisplayName,
    string PasswordHash,
    DateTime CreatedAt);
