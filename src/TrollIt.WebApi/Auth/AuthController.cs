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
    LoginUseCase login,
    ResetPasswordUseCase resetPassword) : ControllerBase
{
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
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private Task SignInAsync(UserAccount user) => AuthSession.SignInAsync(HttpContext, user);

    private static AuthenticatedUser ToAuthenticatedUser(UserAccount user) => AuthSession.ToAuthenticatedUser(user);
}
