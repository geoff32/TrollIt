using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Profiles;
using TrollIt.Application.ScriptCalls.UseCases;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.ScriptCalls;

[ApiController]
[Authorize]
[Route("api/trolls/scripts")]
public sealed class ScriptCallsController(
    GetScriptCallUsageUseCase getUsage,
    UpdateScriptCallLimitsUseCase updateLimits) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ScriptCalls(CancellationToken cancellationToken)
    {
        var trollNumber = User.FindFirstValue("troll_number");
        return trollNumber is null
            ? Unauthorized()
            : Ok(await getUsage.GetOwnUsageAsync(trollNumber, cancellationToken));
    }

    [HttpGet("{trollId:int}")]
    public async Task<IActionResult> SharedScriptCalls(int trollId, CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var trollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var viewerUserId) || trollNumber is null)
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await getUsage.GetSharedUsageAsync(viewerUserId, trollNumber, trollId, cancellationToken));
        }
        catch (ProfileOwnerNotFoundException)
        {
            return NotFound();
        }
        catch (ProfileSharingDeniedException exception)
        {
            return NotFound(new ApiMessage(exception.Message));
        }
    }

    [HttpPut]
    public async Task<IActionResult> UpdateScriptCallLimits(
        UpdateTrollScriptCallLimitsRequest request,
        CancellationToken cancellationToken)
    {
        var trollNumber = User.FindFirstValue("troll_number");
        if (trollNumber is null)
        {
            return Unauthorized();
        }

        try
        {
            var limits = new TrollScriptCallLimits(
                request.DynamicLimit,
                request.StaticLimit,
                request.CounterLimit);
            return Ok(await updateLimits.ExecuteAsync(trollNumber, limits, cancellationToken));
        }
        catch (TrollScriptCallLimitOutOfRangeException)
        {
            return BadRequest(new ApiMessage("Les limites d’appels de scripts sont hors plage."));
        }
    }
}

public sealed record UpdateTrollScriptCallLimitsRequest(int DynamicLimit, int StaticLimit, int CounterLimit);
