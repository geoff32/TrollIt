using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.ScriptCalls.UseCases;

namespace TrollIt.WebApi.ScriptCalls;

[ApiController]
[Authorize]
[Route("api/trolls/scripts")]
public sealed class ScriptCallsController(GetScriptCallUsageUseCase getUsage) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ScriptCalls(CancellationToken cancellationToken)
    {
        var trollNumber = User.FindFirstValue("troll_number");
        return trollNumber is null
            ? Unauthorized()
            : Ok(await getUsage.GetOwnUsageAsync(trollNumber, cancellationToken));
    }
}
