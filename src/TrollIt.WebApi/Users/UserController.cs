using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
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
public sealed class UserController(
    RegisterAccountUseCase registerAccount,
    ChangePasswordUseCase changePassword,
    UpdateRestrictedPasswordUseCase updateRestrictedPassword) : ControllerBase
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
}
