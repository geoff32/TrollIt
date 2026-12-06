using System.ComponentModel.DataAnnotations;

namespace TrollIt.WebApi.Auth;

public sealed class RegisterRequest
{
    [Required, RegularExpression(@"^[1-9][0-9]{0,19}$")]
    public required string TrollNumber { get; init; }

    [Required, StringLength(128)]
    public required string RestrictedPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }

    [Required, StringLength(128)]
    public required string PasswordConfirmation { get; init; }
}

/// <summary>Account credentials supplied by the temporary TacticalTool migration.</summary>
public sealed record ImportMigrationAccountRequest
{
    [Required, RegularExpression(@"^[1-9][0-9]{0,19}$")]
    public required string TrollNumber { get; init; }

    [StringLength(128)]
    public string? RestrictedPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }

    [Required, StringLength(128)]
    public required string PasswordConfirmation { get; init; }
}

public sealed class LoginRequest
{
    [Required, RegularExpression(@"^[1-9][0-9]{0,19}$")]
    public required string TrollNumber { get; init; }

    [Required, StringLength(128)]
    public required string Password { get; init; }
}

public sealed class ResetPasswordRequest
{
    [Required, RegularExpression(@"^[1-9][0-9]{0,19}$")]
    public required string TrollNumber { get; init; }

    [Required, StringLength(128)]
    public required string RestrictedPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string NewPassword { get; init; }

    [Required, StringLength(128)]
    public required string PasswordConfirmation { get; init; }
}

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public required string CurrentPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12)]
    public required string NewPassword { get; init; }

    [Required, StringLength(128)]
    public required string PasswordConfirmation { get; init; }
}

public sealed class UpdateRestrictedPasswordRequest
{
    [Required, StringLength(128)]
    public required string RestrictedPassword { get; init; }
}

public sealed record AuthenticatedUser(Guid Id, string TrollNumber, string DisplayName);

public sealed record ImportMigrationAccountResponse(
    AuthenticatedUser User,
    bool AccountExisting,
    bool? ProfileAvailable);
