namespace TrollIt.Infrastructure.Profiles;

public sealed class InvalidTrollCredentialsException : Exception
{
    public InvalidTrollCredentialsException()
        : base("The troll number or restricted password is invalid.")
    {
    }
}
