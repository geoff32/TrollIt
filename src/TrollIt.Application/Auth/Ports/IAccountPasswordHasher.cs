using TrollIt.Domain.Auth;

namespace TrollIt.Application.Auth.Ports;

public interface IAccountPasswordHasher
{
    string HashPassword(string password);

    bool PasswordMatches(UserAccount user, string password);
}
