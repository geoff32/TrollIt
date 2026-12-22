using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using TrollIt.Domain.Auth;

namespace TrollIt.WebApi.Auth;

public static class AuthSession
{
    public static Task SignInAsync(HttpContext httpContext, UserAccount user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim("troll_number", user.TrollNumber.Value)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    public static AuthenticatedUser ToAuthenticatedUser(UserAccount user) =>
        new(user.Id, user.TrollNumber.Value, user.DisplayName);
}
