namespace TrollIt.Domain.Auth;

public static class PasswordConfirmation
{
    public static bool Matches(string password, string confirmation) =>
        string.Equals(password, confirmation, StringComparison.Ordinal);
}
