namespace TrollIt.Application.Auth;

public sealed class PasswordConfirmationMismatchException()
    : Exception("Les mots de passe ne correspondent pas.");

public sealed class AuthenticationFailedException()
    : Exception("The TrollIt credentials are invalid.");

public sealed class AccountNotFoundException()
    : Exception("The TrollIt account was not found.");
