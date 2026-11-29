using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Infrastructure.Auth;
using TrollIt.Infrastructure.Profiles;

namespace TrollIt.WebApi.Auth.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IUserRepository users,
    ITrollProfileService trollProfiles,
    ITrollProfileRepository trollProfileRepository,
    IPasswordHasher<UserRecord> passwordHasher,
    IDataProtectionProvider dataProtectionProvider) : ControllerBase
{
    private readonly IDataProtector restrictedPasswordProtector =
        dataProtectionProvider.CreateProtector("TrollIt.MountyHallRestrictedPassword.v1");

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var trollNumber = request.TrollNumber.Trim();
        TrollProfile profile;
        try
        {
            profile = await trollProfiles.GetProfileAsync(
                trollNumber,
                request.RestrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new
            {
                message = "Numéro de troll ou mot de passe restreint MountyHall incorrect."
            });
        }

        var user = new UserRecord(
            Guid.NewGuid(),
            trollNumber,
            profile.Name,
            string.Empty,
            restrictedPasswordProtector.Protect(request.RestrictedPassword),
            DateTime.UtcNow);
        user = user with { PasswordHash = passwordHasher.HashPassword(user, request.Password) };

        try
        {
            await users.CreateAsync(user, trollNumber, profile, cancellationToken);
        }
        catch (UserAlreadyExistsException)
        {
            return Conflict(new { message = "Ce numéro de troll est déjà associé à un compte." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByTrollNumberAsync(
            request.TrollNumber.Trim(),
            cancellationToken);

        if (user is null ||
            passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Numéro de troll ou mot de passe TrollIt incorrect." });
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var trollNumber = User.FindFirstValue("troll_number");
        var displayName = User.Identity?.Name;

        if (!Guid.TryParse(id, out var userId) || trollNumber is null || displayName is null)
        {
            return Unauthorized();
        }

        return Ok(new AuthenticatedUser(userId, trollNumber, displayName));
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        var profile = await trollProfileRepository.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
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
            new Claim("troll_number", user.TrollNumber)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private static AuthenticatedUser ToAuthenticatedUser(UserRecord user) =>
        new(user.Id, user.TrollNumber, user.DisplayName);
}
