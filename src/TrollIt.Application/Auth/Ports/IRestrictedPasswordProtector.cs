namespace TrollIt.Application.Auth.Ports;

public interface IRestrictedPasswordProtector
{
    string Protect(string restrictedPassword);
    string Unprotect(string protectedRestrictedPassword);
}
