namespace TrollIt.Application.Auth;

public sealed class UserAlreadyExistsException(Exception innerException)
    : Exception("A user with this troll number already exists.", innerException);
