namespace TrollIt.Domain.Groups;

public sealed class InvalidGroupNameException : Exception { }

/// <summary>
/// Single source of truth for the name rules shared by troll groups and hunting groups.
/// </summary>
public static class GroupName
{
    public const int MinLength = 2;
    public const int MaxLength = 64;

    public static string Normalize(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length is < MinLength or > MaxLength)
        {
            throw new InvalidGroupNameException();
        }

        return trimmed;
    }
}
