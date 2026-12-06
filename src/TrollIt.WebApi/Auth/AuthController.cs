using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;
using TrollIt.Domain.ScriptCalls;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Auth;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    RegisterAccountUseCase registerAccount,
    ImportMigrationAccountUseCase importMigrationAccount,
    LoginUseCase login,
    ResetPasswordUseCase resetPassword,
    ChangePasswordUseCase changePassword,
    UpdateRestrictedPasswordUseCase updateRestrictedPassword,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("migration")]
    public async Task<IActionResult> ImportAccount(
        ImportMigrationAccountRequest request,
        CancellationToken cancellationToken)
    {
        var configuredKey = configuration["Migration:Secret"];
        var suppliedKey = Request.Headers["X-TrollIt-Migration-Key"].ToString();
        if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 32 ||
            string.IsNullOrEmpty(suppliedKey) ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey)),
                SHA256.HashData(Encoding.UTF8.GetBytes(suppliedKey))))
        {
            return NotFound();
        }

        ImportMigrationAccountResult result;
        try
        {
            result = await importMigrationAccount.ExecuteAsync(
                new ImportMigrationAccountCommand(
                    request.TrollNumber,
                    request.RestrictedPassword,
                    request.Password,
                    request.PasswordConfirmation),
                cancellationToken);
        }
        catch (PasswordConfirmationMismatchException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        await SignInAsync(result.User);
        return Ok(new ImportMigrationAccountResponse(
            ToAuthenticatedUser(result.User),
            result.AccountExisting,
            result.ProfileAvailable));
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount user;
        try
        {
            user = await registerAccount.ExecuteAsync(
                new RegisterAccountCommand(
                    request.TrollNumber,
                    request.RestrictedPassword,
                    request.Password,
                    request.PasswordConfirmation),
                cancellationToken);
        }
        catch (PasswordConfirmationMismatchException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new ApiMessage("Numéro de troll ou mot de passe restreint MountyHall incorrect."));
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
        catch (UserAlreadyExistsException)
        {
            return Conflict(new ApiMessage("Ce numéro de troll est déjà associé à un compte."));
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount user;
        try
        {
            user = await login.ExecuteAsync(request.TrollNumber, request.Password, cancellationToken);
        }
        catch (AuthenticationFailedException)
        {
            return Unauthorized(new ApiMessage("Numéro de troll ou mot de passe TrollIt incorrect."));
        }

        await SignInAsync(user);
        return Ok(ToAuthenticatedUser(user));
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        const string resetFailedMessage =
            "Vérifiez le numéro de troll, le mot de passe restreint MountyHall et l’existence du compte TrollIt.";
        try
        {
            await resetPassword.ExecuteAsync(
                new ResetPasswordCommand(
                    request.TrollNumber,
                    request.RestrictedPassword,
                    request.NewPassword,
                    request.PasswordConfirmation),
                cancellationToken);
        }
        catch (PasswordConfirmationMismatchException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new ApiMessage(resetFailedMessage));
        }
        catch (AccountNotFoundException)
        {
            return Unauthorized(new ApiMessage(resetFailedMessage));
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }

        return Ok(new ApiMessage("Le mot de passe TrollIt a été réinitialisé."));
    }

    [Authorize]
    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentAccount(out var userId, out var trollNumber))
        {
            return Unauthorized();
        }

        try
        {
            await changePassword.ExecuteAsync(
                userId,
                trollNumber,
                new ChangePasswordCommand(request.CurrentPassword, request.NewPassword, request.PasswordConfirmation),
                cancellationToken);
        }
        catch (PasswordConfirmationMismatchException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (InvalidCurrentPasswordException)
        {
            return Unauthorized(new ApiMessage("Le mot de passe TrollIt actuel est incorrect."));
        }
        catch (AccountNotFoundException)
        {
            return Unauthorized();
        }

        return Ok(new ApiMessage("Votre mot de passe TrollIt a été modifié."));
    }

    [Authorize]
    [HttpPost("restricted-password")]
    public async Task<IActionResult> UpdateRestrictedPassword(
        UpdateRestrictedPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentAccount(out var userId, out var trollNumber))
        {
            return Unauthorized();
        }

        try
        {
            await updateRestrictedPassword.ExecuteAsync(
                userId,
                trollNumber,
                request.RestrictedPassword,
                cancellationToken);
        }
        catch (InvalidTrollCredentialsException)
        {
            return Unauthorized(new ApiMessage("Le mot de passe restreint MountyHall est incorrect."));
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
        catch (AccountNotFoundException)
        {
            return Unauthorized();
        }

        return Ok(new ApiMessage("Le mot de passe restreint MountyHall a été mis à jour."));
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
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private bool TryGetCurrentAccount(out Guid userId, out string trollNumber)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out userId) || currentTrollNumber is null)
        {
            trollNumber = string.Empty;
            return false;
        }

        trollNumber = currentTrollNumber;
        return true;
    }

    private Task SignInAsync(UserAccount user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim("troll_number", user.TrollNumber.Value)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private static AuthenticatedUser ToAuthenticatedUser(UserAccount user) =>
        new(user.Id, user.TrollNumber.Value, user.DisplayName);
}
