using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Infrastructure.Groups;

namespace TrollIt.WebApi.Groups;

[ApiController]
[Authorize]
[Route("api/groups")]
public sealed class TrollGroupsController(ITrollGroupRepository groups) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        return Ok(await groups.GetForUserAsync(userId, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreateGroupRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length is < 2 or > 64)
        {
            return BadRequest(new { message = "Le nom du groupe doit contenir entre 2 et 64 caractères." });
        }

        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var group = await groups.CreateAsync(userId, name, cancellationToken);
        return Created("/api/groups", group);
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
            await groups.JoinAsync(userId, request.InviteCode, cancellationToken);
            return NoContent();
        }
        catch (GroupInvitationNotFoundException)
        {
            return NotFound(new { message = "Ce code d’invitation est invalide ou expiré." });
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
            var profiles = await groups.GetProfilesAsync(groupId, userId, cancellationToken);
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
                new TrollPosition(
                    groupProfile.Profile.Situation.X,
                    groupProfile.Profile.Situation.Y,
                    groupProfile.Profile.Situation.N),
                groupProfile.Profile.Situation.Exhaustion,
                groupProfile.Profile.Characteristics,
                groupProfile.Profile.Spells,
                groupProfile.Profile.Skills,
                groupProfile.Profile.Flies,
                groupProfile.Profile.FliesRetrievedAt,
                groupProfile.Profile.BonusMaluses,
                groupProfile.Profile.Equipment,
                groupProfile.Profile.EquipmentRetrievedAt,
                groupProfile.Profile.Situation)));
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
            return Ok(await groups.GetMembersAsync(groupId, userId, cancellationToken));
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
            return Ok(await groups.GetInvitationsAsync(groupId, userId, cancellationToken));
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
            return Ok(await groups.CreateInvitationAsync(groupId, userId, cancellationToken));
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
            await groups.DeleteInvitationAsync(groupId, invitationId, userId, cancellationToken);
            return NoContent();
        }
        catch (GroupAccessDeniedException)
        {
            return Forbid();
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
            await groups.RemoveMemberAsync(groupId, memberUserId, userId, cancellationToken);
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
            await groups.LeaveAsync(groupId, userId, cancellationToken);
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
        if (request.Role is not ("member" or "administrator"))
        {
            return BadRequest(new { message = "Le rôle doit être « membre » ou « administrateur »." });
        }

        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await groups.SetMemberRoleAsync(groupId, memberUserId, userId, request.Role, cancellationToken);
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

    [HttpPatch("{groupId:guid}")]
    public async Task<IActionResult> Rename(
        Guid groupId,
        RenameGroupRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length is < 2 or > 64)
        {
            return BadRequest(new { message = "Le nom du groupe doit contenir entre 2 et 64 caractères." });
        }

        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await groups.RenameAsync(groupId, userId, name, cancellationToken);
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

    [HttpDelete("{groupId:guid}")]
    public async Task<IActionResult> Delete(Guid groupId, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        try
        {
            await groups.DeleteAsync(groupId, userId, cancellationToken);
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
            await groups.TransferOwnershipAsync(groupId, request.NewOwnerUserId, userId, cancellationToken);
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
