using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Profiles;
using TrollIt.Application.ScriptCalls.UseCases;
using TrollIt.WebApi.Auth;

namespace TrollIt.WebApi.ScriptCalls;

[ApiController]
[Authorize]
[Route("api/trolls/scripts")]
public sealed class SharedScriptCallsController(GetScriptCallUsageUseCase getUsage) : ControllerBase
{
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
}
