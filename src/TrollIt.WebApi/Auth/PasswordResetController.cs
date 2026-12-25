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
public sealed class PasswordResetController(ResetPasswordUseCase resetPassword) : ControllerBase
{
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
}
