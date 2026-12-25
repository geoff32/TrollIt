using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Application.Auth;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Users;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UserPasswordController(
    ChangePasswordUseCase changePassword,
    UpdateRestrictedPasswordUseCase updateRestrictedPassword) : ControllerBase
{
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
