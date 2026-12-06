using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Domain.Groups;
using TrollIt.Application.Groups;
using TrollIt.Application.Groups.UseCases;
using TrollIt.WebApi.Profiles;

namespace TrollIt.WebApi.Groups;

[ApiController]
[Authorize]
[Route("api/groups")]
public sealed class TrollGroupsController(
    GetTrollGroupsUseCase getGroups,
    CreateTrollGroupUseCase createGroup,
    GetTrollGroupProfilesUseCase getProfiles,
    GetTrollGroupMembersUseCase getMembers,
    ManageTrollGroupInvitationsUseCase invitations,
    ManageTrollGroupMembershipUseCase membership,
    ManageTrollGroupUseCase manageGroup,
    SetTrollGroupMemberRoleUseCase setMemberRole,
    JoinTrollGroupUseCase joinGroup) : ControllerBase
{
    private const string GroupNameMessage = "Le nom du groupe doit contenir entre 2 et 64 caractères.";

    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await getGroups.GetForUserAsync(userId, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var group = await createGroup.CreateAsync(userId, request.Name, cancellationToken);
            return Created("/api/groups", group);
        }
        catch (InvalidGroupNameException)
        {
            return BadRequest(new ApiMessage(GroupNameMessage));
        }
    }

    [HttpPost("join")]
    public async Task<IActionResult> Join(
        JoinGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await joinGroup.JoinAsync(userId, request.InviteCode, cancellationToken);
            return NoContent();
        }
        catch (GroupInvitationNotFoundException)
        {
            return NotFound(new ApiMessage("Ce code d’invitation est invalide ou expiré."));
        }
    }

    [HttpGet("{groupId:guid}/profiles")]
    public async Task<IActionResult> GetProfiles(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            var profiles = await getProfiles.GetAsync(groupId, userId, cancellationToken);
            return Ok(profiles.Select(groupProfile => new SharedGroupProfile(
                groupProfile.UserId,
                groupProfile.Profile.TrollId,
                groupProfile.Profile.Name,
                groupProfile.Profile.Race,
                groupProfile.Profile.ShortRaceName,
                groupProfile.Profile.Level,
                groupProfile.Profile.Situation.ActionPoints,
                groupProfile.Profile.Situation.Dla,
                groupProfile.Profile.RetrievedAt,
                new PositionResponse(
                    groupProfile.Profile.Situation.Position.X,
                    groupProfile.Profile.Situation.Position.Y,
                    groupProfile.Profile.Situation.Position.N),
                groupProfile.Profile.Situation.Exhaustion,
                groupProfile.Profile.Characteristics,
                groupProfile.Profile.Spells,
                groupProfile.Profile.Skills,
                groupProfile.Profile.Flies.Select(TrollFlyResponse.From).ToArray(),
                groupProfile.Profile.FliesRetrievedAt,
                groupProfile.Profile.BonusMaluses,
                groupProfile.Profile.Equipment.Select(TrollEquipmentResponse.From).ToArray(),
                groupProfile.Profile.EquipmentRetrievedAt,
                TrollSituationResponse.From(groupProfile.Profile.Situation))));
        }
        catch (GroupAccessDeniedException)
        {
            return NotFound();
        }
    }

    [HttpGet("{groupId:guid}/members")]
    public async Task<IActionResult> GetMembers(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await getMembers.GetAsync(groupId, userId, cancellationToken));
        }
        catch (GroupAccessDeniedException)
        {
            return NotFound();
        }
    }

    [HttpGet("{groupId:guid}/invitations")]
    public async Task<IActionResult> GetInvitations(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await invitations.GetAsync(groupId, userId, cancellationToken));
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
    }

    [HttpPost("{groupId:guid}/invitations")]
    public async Task<IActionResult> CreateInvitation(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            return Ok(await invitations.CreateAsync(groupId, userId, cancellationToken));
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

    [HttpDelete("{groupId:guid}/invitations/{invitationId:guid}")]
    public async Task<IActionResult> DeleteInvitation(
        Guid groupId,
        Guid invitationId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await invitations.DeleteAsync(groupId, invitationId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupInvitationNotFoundException)
        {
            return NotFound(new ApiMessage("L’invitation n’existe pas."));
        }
    }

    [HttpDelete("{groupId:guid}/members/{memberUserId:guid}")]
    public async Task<IActionResult> RemoveMember(
        Guid groupId,
        Guid memberUserId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await membership.RemoveMemberAsync(groupId, memberUserId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupMemberNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpDelete("{groupId:guid}/leave")]
    public async Task<IActionResult> Leave(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await membership.LeaveAsync(groupId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupMemberNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPatch("{groupId:guid}/members/{memberUserId:guid}/role")]
    public async Task<IActionResult> SetMemberRole(
        Guid groupId,
        Guid memberUserId,
        SetGroupMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await setMemberRole.SetRoleAsync(groupId, memberUserId, userId, request.Role, cancellationToken);
            return NoContent();
        }
        catch (InvalidGroupRoleException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupMemberNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPatch("{groupId:guid}")]
    public async Task<IActionResult> Rename(
        Guid groupId,
        RenameGroupRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await manageGroup.RenameAsync(groupId, userId, request.Name, cancellationToken);
            return NoContent();
        }
        catch (InvalidGroupNameException)
        {
            return BadRequest(new ApiMessage(GroupNameMessage));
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

    [HttpDelete("{groupId:guid}")]
    public async Task<IActionResult> Delete(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await manageGroup.DeleteAsync(groupId, userId, cancellationToken);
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

    [HttpPost("{groupId:guid}/transfer-ownership")]
    public async Task<IActionResult> TransferOwnership(
        Guid groupId,
        TransferOwnershipRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await membership.TransferOwnershipAsync(groupId, request.NewOwnerUserId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
        }
        catch (GroupMemberNotFoundException)
        {
            return NotFound();
        }
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
