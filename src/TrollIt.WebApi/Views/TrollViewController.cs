using TrollIt.Application.Diplomacy.UseCases;
using TrollIt.Application.Profiles;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Domain.ScriptCalls;
using TrollIt.Domain.Profiles;
using TrollIt.Application.Views.Ports;
using TrollIt.Application.Views.UseCases;
using static TrollIt.WebApi.Auth.AuthResponses;
using TrollIt.WebApi.Views;

namespace TrollIt.WebApi.Mountyhall;

[ApiController]
[Authorize]
[Route("api/trolls/view")]
public sealed class TrollViewController(
    GetOwnTrollViewUseCase getOwnView,
    RefreshOwnTrollViewUseCase refreshOwnView,
    GetSharedTrollViewUseCase getSharedView,
    RefreshSharedTrollViewUseCase refreshSharedView,
    GetTrollDiplomacyUseCase getTrollDiplomacy,
    IPublicTrollDirectory publicTrollDirectory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> View(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var currentUserId))
        {
            return Unauthorized();
        }

        var view = await getOwnView.GetAsync(currentUserId, cancellationToken);
        var customDiplomacy = await getTrollDiplomacy.GetCustomRelationsAsync(currentUserId, cancellationToken);
        return Ok(TrollViewResponse.From(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
            view,
            ParseTrollId(User.FindFirstValue("troll_number")),
            customDiplomacy,
            cancellationToken)));
    }

    [HttpGet("guilds")]
    public async Task<IActionResult> Guilds(CancellationToken cancellationToken)
    {
        return Ok(await publicTrollDirectory.GetPublicGuildNamesAsync(cancellationToken));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> RefreshView(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        try
        {
            var refreshedView = await refreshOwnView.RefreshAsync(currentUserId, currentTrollNumber, cancellationToken);
            if (refreshedView is null)
            {
                return NotFound();
            }

            var customDiplomacy = await getTrollDiplomacy.GetCustomRelationsAsync(currentUserId, cancellationToken);
            return Ok(TrollViewResponse.From(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
                refreshedView,
                ParseTrollId(currentTrollNumber),
                customDiplomacy,
                cancellationToken)));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
    }

    [HttpGet("shared/{trollId:int}")]
    public async Task<IActionResult> SharedView(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var viewerUserId))
        {
            return Unauthorized();
        }

        try
        {
            var view = await getSharedView.GetAsync(trollId, viewerUserId, cancellationToken);
            var customDiplomacy = await getTrollDiplomacy.GetCustomRelationsAsync(viewerUserId, cancellationToken);
            return Ok(TrollViewResponse.From(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
                view,
                trollId,
                customDiplomacy,
                cancellationToken)));
        }
        catch (ProfileSharingDeniedException exception)
        {
            return NotFound(new ApiMessage(exception.Message));
        }
    }

    [HttpPost("shared/{trollId:int}/refresh")]
    public async Task<IActionResult> RefreshSharedView(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var viewerUserId))
        {
            return Unauthorized();
        }

        try
        {
            var refreshedView = await refreshSharedView.RefreshAsync(trollId, viewerUserId, cancellationToken);
            var customDiplomacy = await getTrollDiplomacy.GetCustomRelationsAsync(viewerUserId, cancellationToken);
            return Ok(TrollViewResponse.From(await publicTrollDirectory.EnrichWithPublicTrollDetailsAsync(
                refreshedView,
                trollId,
                customDiplomacy,
                cancellationToken)));
        }
        catch (ProfileSharingDeniedException exception)
        {
            return NotFound(new ApiMessage(exception.Message));
        }
        catch (InvalidTrollCredentialsException)
        {
            return Conflict(new
            {
                message = "Le mot de passe restreint MountyHall enregistré n’est plus valide."
            });
        }
        catch (TrollScriptCallLimitExceededException exception)
        {
            return TooManyRequests(exception);
        }
    }

    private static int? ParseTrollId(string? trollNumber) =>
        int.TryParse(trollNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var trollId)
            ? trollId
            : null;
}
