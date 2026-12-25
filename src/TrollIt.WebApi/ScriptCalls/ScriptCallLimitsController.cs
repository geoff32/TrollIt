using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.ScriptCalls.UseCases;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;

namespace TrollIt.WebApi.ScriptCalls;

[ApiController]
[Authorize]
[Route("api/trolls/scripts")]
public sealed class ScriptCallLimitsController(UpdateScriptCallLimitsUseCase updateLimits) : ControllerBase
{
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

public sealed record UpdateTrollScriptCallLimitsRequest(
    [property: JsonRequired] int DynamicLimit,
    [property: JsonRequired] int StaticLimit,
    [property: JsonRequired] int CounterLimit);
