using System.ComponentModel.DataAnnotations;

namespace TrollIt.WebApi.Auth;

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(320)]
    public required string Email { get; init; }

    [Required, StringLength(32, MinimumLength = 3)]
    public required string DisplayName { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(320)]
    public required string Email { get; init; }

    [Required, StringLength(128)]
    public required string Password { get; init; }
}

public sealed record AuthenticatedUser(Guid Id, string Email, string DisplayName);
