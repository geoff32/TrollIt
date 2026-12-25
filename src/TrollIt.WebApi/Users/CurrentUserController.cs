using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Auth;
using TrollIt.WebApi.Auth;

namespace TrollIt.WebApi.Users;

[ApiController]
[Route("api/users")]
public sealed class CurrentUserController : ControllerBase
{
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
}
