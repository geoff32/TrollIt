namespace TrollIt.Domain.Auth;

/// <summary>
/// TrollIt account aggregate. Hashing and verification of passwords are performed by the application layer;
/// the aggregate only stores the resulting hashes and enforces the account rules.
/// </summary>
public sealed record UserAccount
{
    private UserAccount(
        Guid id,
        TrollNumber trollNumber,
        string displayName,
        string passwordHash,
        DateTime createdAt)
    {
        Id = id;
        TrollNumber = trollNumber;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }
    public TrollNumber TrollNumber { get; }
    public string DisplayName { get; private init; }
    public string PasswordHash { get; private init; }
    public DateTime CreatedAt { get; }

    /// <summary>Rebuilds an account already stored by the persistence layer, without re-applying registration rules.</summary>
    public static UserAccount Restore(
        Guid id,
        TrollNumber trollNumber,
        string displayName,
        string passwordHash,
        DateTime createdAt) =>
        new(id, trollNumber, displayName, passwordHash, createdAt);

    public static UserAccount Register(
        Guid id,
        TrollNumber trollNumber,
        string? profileName,
        string passwordHash,
        DateTime createdAt)
    {
        var displayName = string.IsNullOrWhiteSpace(profileName) ? $"Troll {trollNumber}" : profileName.Trim();

        return new UserAccount(
            id,
            trollNumber,
            displayName,
            RequireValue(passwordHash),
            createdAt);
    }

    /// <param name="currentPasswordMatches">Verification of the current password, evaluated by the aggregate before any change.</param>
    public UserAccount ChangePassword(Func<bool> currentPasswordMatches, string newPasswordHash)
    {
        if (!currentPasswordMatches())
        {
            throw new InvalidCurrentPasswordException();
        }

        return this with { PasswordHash = RequireValue(newPasswordHash) };
    }

    /// <summary>
    /// Replaces the TrollIt password. When <paramref name="profileName"/> is provided, it replaces the display name
    /// with the MountyHall profile name; when null or blank, the current display name is kept.
    /// </summary>
    public UserAccount ResetPassword(string newPasswordHash, string? profileName) =>
        this with
        {
            PasswordHash = RequireValue(newPasswordHash),
            DisplayName = string.IsNullOrWhiteSpace(profileName) ? DisplayName : profileName.Trim()
        };

    private static string RequireValue(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            throw new InvalidUserAccountException();
        }

        return value;
    }
}

public sealed class InvalidUserAccountException()
    : Exception("Les informations du compte TrollIt sont invalides.");

public sealed class InvalidCurrentPasswordException()
    : Exception("Le mot de passe TrollIt actuel est incorrect.");
