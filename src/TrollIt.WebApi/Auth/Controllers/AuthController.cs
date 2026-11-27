using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace TrollIt.WebApi.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IUserRepository users,
    IPasswordHasher<UserRecord> passwordHasher) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();
        var user = new UserRecord(
            Guid.NewGuid(),
            email,
            request.DisplayName.Trim(),
            string.Empty,
            DateTime.UtcNow);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, request.Password) };

        try
        {
            await users.CreateAsync(user, normalizedEmail, cancellationToken);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return Conflict(new { message = "Cette adresse e-mail est déjà utilisée." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(
            request.Email.Trim().ToUpperInvariant(),
            cancellationToken);

        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Adresse e-mail ou mot de passe incorrect." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email);
        var displayName = User.Identity?.Name;

        if (!Guid.TryParse(id, out var userId) || email is null || displayName is null)
        {
            return Unauthorized();
        }

        return Ok(new AuthenticatedUser(userId, email, displayName));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private Task SignInAsync(UserRecord user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Email, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private static AuthenticatedUser ToAuthenticatedUser(UserRecord user) =>
        new(user.Id, user.Email, user.DisplayName);
}
