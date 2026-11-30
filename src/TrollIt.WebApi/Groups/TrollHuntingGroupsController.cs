using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Infrastructure.Groups;

namespace TrollIt.WebApi.Groups;

[ApiController]
[Authorize]
[Route("api/groups")]
public sealed class TrollHuntingGroupsController(
    ITrollGroupRepository groups,
    ITrollHuntingGroupRepository huntingGroups) : ControllerBase
{
    [HttpGet("hunting")]
    public async Task<IActionResult> GetHuntingGroups(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return Ok(await huntingGroups.GetForUserAsync(userId, cancellationToken));
    }

    [HttpPost("hunting")]
    public async Task<IActionResult> CreateHuntingGroup(
        CreateTrollHuntingGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!IsValid(request.Name, request.GroupIds, request.TrollUserIds, userId, out var name))
            return BadRequest(new { message = "Indiquez un nom et des trolls valides, hors de votre profil." });

        try
        {
            var id = await huntingGroups.CreateAsync(
                userId,
                name,
                request.GroupIds,
                request.TrollUserIds,
                cancellationToken);
            return Created("/api/groups/hunting", new { id, name });
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (InvalidHuntingGroupException)
        {
            return BadRequest(new { message = "Les trolls doivent appartenir au groupe de partage ou déjà partager leur profil avec vous." });
        }
    }

    [HttpPut("hunting/{huntingGroupId:guid}")]
    public async Task<IActionResult> UpdateHuntingGroup(
        Guid huntingGroupId,
        UpdateTrollHuntingGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (!IsValid(request.Name, request.GroupIds, request.TrollUserIds, userId, out var name))
            return BadRequest(new { message = "Indiquez un nom et des trolls valides, hors de votre profil." });

        try
        {
            await huntingGroups.UpdateAsync(
                huntingGroupId,
                userId,
                name,
                request.GroupIds,
                request.TrollUserIds,
                cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidHuntingGroupException)
        {
            return BadRequest(new { message = "Les trolls doivent appartenir au groupe de partage ou déjà partager leur profil avec vous." });
        }
    }

    [HttpDelete("hunting/{huntingGroupId:guid}")]
    public async Task<IActionResult> DeleteHuntingGroup(
        Guid huntingGroupId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            await huntingGroups.DeleteAsync(huntingGroupId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("favorite")]
    public async Task<IActionResult> GetFavorite(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return new JsonResult(await groups.GetFavoriteAsync(userId, cancellationToken));
    }

    [HttpPut("favorite")]
    public async Task<IActionResult> SetFavorite(
        TrollGroupFavoriteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        if (request.Type is not ("group" or "sharedHuntingGroup" or "privateHuntingGroup"))
            return BadRequest(new { message = "Le type de favori doit être « group », « sharedHuntingGroup » ou « privateHuntingGroup »." });

        try
        {
            await groups.SetFavoriteAsync(userId, request.Type, request.Id, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (InvalidHuntingGroupException)
        {
            return BadRequest(new { message = "Le favori est invalide." });
        }
    }

    [HttpDelete("favorite")]
    public async Task<IActionResult> ClearFavorite(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        await groups.SetFavoriteAsync(userId, null, null, cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static bool IsValid(
        string? value,
        IReadOnlyList<Guid>? groupIds,
        IReadOnlyList<Guid>? trollUserIds,
        Guid userId,
        out string name)
    {
        name = value?.Trim() ?? string.Empty;
        return name.Length is >= 2 and <= 64
            && groupIds is not null
            && groupIds.All(id => id != Guid.Empty)
            && groupIds.Distinct().Count() == groupIds.Count
            && trollUserIds is not null
            && (groupIds.Count > 0 || !trollUserIds.Contains(userId))
            && trollUserIds.All(id => id != Guid.Empty)
            && trollUserIds.Distinct().Count() == trollUserIds.Count;
    }
}

public sealed class CreateTrollHuntingGroupRequest
{
    [Required, StringLength(64, MinimumLength = 2)]
    public required string Name { get; init; }

    [Required]
    public required IReadOnlyList<Guid> GroupIds { get; init; }

    [Required]
    public required IReadOnlyList<Guid> TrollUserIds { get; init; }
}

public sealed class UpdateTrollHuntingGroupRequest
{
    [Required, StringLength(64, MinimumLength = 2)]
    public required string Name { get; init; }

    [Required]
    public required IReadOnlyList<Guid> GroupIds { get; init; }

    [Required]
    public required IReadOnlyList<Guid> TrollUserIds { get; init; }
}

public sealed class TrollGroupFavoriteRequest
{
    [Required]
    public required string Type { get; init; }

    [Required]
    public required Guid Id { get; init; }
}
