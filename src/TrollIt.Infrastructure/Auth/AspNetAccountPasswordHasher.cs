using Microsoft.AspNetCore.Identity;
using TrollIt.Application.Auth.Ports;
using TrollIt.Domain.Auth;

namespace TrollIt.Infrastructure.Auth;

public sealed class AspNetAccountPasswordHasher(IPasswordHasher<UserAccount> passwordHasher)
    : IAccountPasswordHasher
{
    // The ASP.NET hasher does not use the user to hash, so no account is needed before registration.
    public string HashPassword(string password) =>
        passwordHasher.HashPassword(null!, password);

    public bool PasswordMatches(UserAccount user, string password) =>
        passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
