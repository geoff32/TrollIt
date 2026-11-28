namespace TrollIt.Infrastructure.Auth;

public sealed class UserAlreadyExistsException(Exception innerException)
    : Exception("A user with this email address already exists.", innerException);
