using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Profiles;
using TrollIt.Application.Profiles.UseCases;
using TrollIt.Domain.Profiles;
using TrollIt.Domain.ScriptCalls;
using TrollIt.WebApi.Auth;
using static TrollIt.WebApi.Auth.AuthResponses;

namespace TrollIt.WebApi.Profiles;

[ApiController]
[Authorize]
[Route("api/trolls/profile")]
public sealed class TrollProfileController(
    GetTrollProfileUseCase getProfile,
    RefreshTrollProfileUseCase refreshProfile) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        var profile = await getProfile.ExecuteAsync(userId, cancellationToken);
        return profile is null ? NotFound() : Ok(TrollProfileResponse.From(profile));
    }

    [HttpPost("refresh")]
    public Task<IActionResult> RefreshProfile(
        RefreshProfileRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async (viewerId, trollNumber) =>
        {
            var profile = await refreshProfile.RefreshProfileAsync(viewerId, trollNumber, request.TrollId, cancellationToken);
            return profile is null ? NotFound() : Ok(TrollProfileResponse.From(profile));
        });

    [HttpPost("bonus-maluses/refresh")]
    public Task<IActionResult> RefreshBonusMaluses(
        RefreshProfileRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async (viewerId, trollNumber) =>
        {
            var bonusMaluses = await refreshProfile.RefreshBonusMalusesAsync(
                viewerId,
                trollNumber,
                request.TrollId,
                cancellationToken);
            return Ok(bonusMaluses);
        });

    [HttpPost("flies/refresh")]
    public Task<IActionResult> RefreshFlies(
        RefreshProfileRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async (viewerId, trollNumber) =>
        {
            var result = await refreshProfile.RefreshFliesAsync(viewerId, trollNumber, request.TrollId, cancellationToken);
            return Ok(new FliesResponse(result.Flies.Select(TrollFlyResponse.From).ToArray(), result.RetrievedAt));
        });

    [HttpPost("equipment/refresh")]
    public Task<IActionResult> RefreshEquipment(
        RefreshProfileRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(async (viewerId, trollNumber) =>
        {
            var result = await refreshProfile.RefreshEquipmentAsync(
                viewerId,
                trollNumber,
                request.TrollId,
                cancellationToken);
            return Ok(new EquipmentResponse(result.Equipment.Select(TrollEquipmentResponse.From).ToArray(), result.RetrievedAt));
        });

    private async Task<IActionResult> ExecuteAsync(Func<Guid, string, Task<IActionResult>> action)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var currentTrollNumber = User.FindFirstValue("troll_number");
        if (!Guid.TryParse(id, out var currentUserId) || currentTrollNumber is null)
        {
            return Unauthorized();
        }

        try
        {
            return await action(currentUserId, currentTrollNumber);
        }
        catch (ProfileOwnerNotFoundException)
        {
            return NotFound();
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
}

public sealed record RefreshProfileRequest(int? TrollId);

public sealed record FliesResponse(IReadOnlyList<TrollFlyResponse> Flies, DateTime FliesRetrievedAt);

public sealed record EquipmentResponse(IReadOnlyList<TrollEquipmentResponse> Equipment, DateTime EquipmentRetrievedAt);
