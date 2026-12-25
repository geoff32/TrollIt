using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Users;

[ApiController]
[Route("api/users")]
public sealed class UserController(RegisterAccountUseCase registerAccount) : ControllerBase
{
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

        await AuthSession.SignInAsync(HttpContext, user);
        return Ok(AuthSession.ToAuthenticatedUser(user));
    }
}
