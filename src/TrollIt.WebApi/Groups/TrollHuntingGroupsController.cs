using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Domain.Groups;
using TrollIt.Application.Groups;
using TrollIt.Application.Groups.Ports;
using TrollIt.Application.Groups.UseCases;

namespace TrollIt.WebApi.Groups;

[ApiController]
[Authorize]
[Route("api/groups")]
public sealed class TrollHuntingGroupsController(
    GetTrollGroupFavoriteUseCase getFavorite,
    ITrollHuntingGroupRepository huntingGroups,
    CreateTrollHuntingGroupUseCase createHuntingGroup,
    UpdateTrollHuntingGroupUseCase updateHuntingGroup,
    DeleteTrollHuntingGroupUseCase deleteHuntingGroup,
    SetTrollGroupFavoriteUseCase setFavorite) : ControllerBase
{
    private static readonly string GroupNameMessage =
        $"Le nom du groupe doit contenir entre {GroupName.MinLength} et {GroupName.MaxLength} caractères.";
    private const string PrivateCreatorMessage = "Un groupe de chasse privé ne peut pas inclure son créateur.";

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

        try
        {
            var id = await createHuntingGroup.CreateAsync(
                userId,
                request.Name,
                request.SharingGroupId,
                request.TrollUserIds,
                cancellationToken);
            return Created("/api/groups/hunting", new CreatedHuntingGroupResponse(id, request.Name.Trim()));
        }
        catch (InvalidHuntingGroupSelectionException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (InvalidGroupNameException)
        {
            return BadRequest(new ApiMessage(GroupNameMessage));
        }
        catch (PrivateHuntingGroupCreatorException)
        {
            return BadRequest(new ApiMessage(PrivateCreatorMessage));
        }
        catch (InvalidHuntingGroupException)
        {
            return BadRequest(new ApiMessage("Les trolls doivent appartenir au groupe de partage ou déjà partager leur profil avec vous."));
        }
    }

    [HttpPut("hunting/{huntingGroupId:guid}")]
    public async Task<IActionResult> UpdateHuntingGroup(
        Guid huntingGroupId,
        UpdateTrollHuntingGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            await updateHuntingGroup.UpdateAsync(
                huntingGroupId,
                userId,
                request.Name,
                request.SharingGroupId,
                request.TrollUserIds,
                cancellationToken);
            return NoContent();
        }
        catch (InvalidHuntingGroupSelectionException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (InvalidGroupNameException)
        {
            return BadRequest(new ApiMessage(GroupNameMessage));
        }
        catch (GroupNotFoundException)
        {
            return NotFound();
        }
        catch (PrivateHuntingGroupCreatorException)
        {
            return BadRequest(new ApiMessage(PrivateCreatorMessage));
        }
        catch (InvalidHuntingGroupException)
        {
            return BadRequest(new ApiMessage("Les trolls doivent appartenir au groupe de partage ou déjà partager leur profil avec vous."));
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
            await deleteHuntingGroup.DeleteAsync(huntingGroupId, userId, cancellationToken);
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
        return Ok(await getFavorite.GetAsync(userId, cancellationToken));
    }

    [HttpPut("favorite")]
    public async Task<IActionResult> SetFavorite(
        TrollGroupFavoriteRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();

        try
        {
            await setFavorite.SetAsync(userId, request.Type, request.Id, cancellationToken);
            return NoContent();
        }
        catch (InvalidGroupFavoriteTypeException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
    }

    [HttpDelete("favorite")]
    public async Task<IActionResult> ClearFavorite(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        await setFavorite.ClearAsync(userId, cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed class CreateTrollHuntingGroupRequest
{
    [Required, StringLength(GroupName.MaxLength, MinimumLength = GroupName.MinLength)]
    public required string Name { get; init; }

    public Guid? SharingGroupId { get; init; }

    [Required]
    public required IReadOnlyList<Guid> TrollUserIds { get; init; }
}

public sealed class UpdateTrollHuntingGroupRequest
{
    [Required, StringLength(GroupName.MaxLength, MinimumLength = GroupName.MinLength)]
    public required string Name { get; init; }

    public Guid? SharingGroupId { get; init; }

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

public sealed record CreatedHuntingGroupResponse(Guid Id, string Name);
