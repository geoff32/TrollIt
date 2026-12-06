using Microsoft.AspNetCore.DataProtection;
using TrollIt.Application.Auth.Ports;

namespace TrollIt.Infrastructure.Auth;

public static class RestrictedPasswordProtection
{
    public const string Purpose = "TrollIt.MountyHallRestrictedPassword.v1";
}

public sealed class DataProtectionRestrictedPasswordProtector(IDataProtectionProvider dataProtectionProvider)
    : IRestrictedPasswordProtector
{
    private readonly IDataProtector protector =
        dataProtectionProvider.CreateProtector(RestrictedPasswordProtection.Purpose);

    public string Protect(string restrictedPassword) => protector.Protect(restrictedPassword);

    public string Unprotect(string protectedRestrictedPassword) => protector.Unprotect(protectedRestrictedPassword);
}
