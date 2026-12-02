using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TrollIt.Infrastructure.Profiles;

namespace TrollIt.Infrastructure.Groups;

public sealed class SqlTrollGroupRepository(
    IConfiguration configuration,
    IDataProtectionProvider dataProtectionProvider) : ITrollGroupRepository
{
    private readonly IDataProtector invitationProtector =
        dataProtectionProvider.CreateProtector("TrollIt.GroupInvitations");

    public async Task<IReadOnlyList<TrollGroup>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var groups = await connection.QueryAsync<TrollGroup>(
            new CommandDefinition(
                "dbo.TrollGroups_GetForUser",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        return groups.AsList();
    }

    public async Task<TrollGroupFavorite?> GetFavoriteAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<TrollGroupFavorite>(
            new CommandDefinition(
                "dbo.TrollUserGroupFavorites_Get",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task SetFavoriteAsync(
        Guid userId,
        string? type,
        Guid? id,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    "dbo.TrollUserGroupFavorites_Set",
                    new { UserId = userId, Type = type, Id = id },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            throw new GroupAccessDeniedException();
        }
        catch (SqlException exception) when (exception.Number == 50006)
        {
            throw new InvalidHuntingGroupException();
        }
    }

    public async Task<TrollGroup> CreateAsync(
        Guid userId,
        string name,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(
            new CommandDefinition(
                "dbo.TrollGroups_Create",
                new { Id = id, Name = name.Trim(), CreatedByUserId = userId, CreatedAt = createdAt },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        return new TrollGroup(id, name.Trim(), createdAt, "owner");
    }

    public async Task JoinAsync(Guid userId, string inviteCode, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    "dbo.TrollGroups_Join",
                    new
                    {
                        UserId = userId,
                        InviteCodeHash = HashInviteCode(inviteCode),
                        JoinedAt = DateTime.UtcNow,
                        Now = DateTime.UtcNow
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number == 50001)
        {
            throw new GroupInvitationNotFoundException();
        }
    }

    public async Task<IReadOnlyList<TrollGroupProfile>> GetProfilesAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            using var results = await connection.QueryMultipleAsync(new CommandDefinition(
                    "dbo.TrollProfiles_GetForGroup",
                    new { GroupId = groupId, ViewerUserId = viewerUserId },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
            var profiles = (await results.ReadAsync<TrollProfileRow>()).AsList();
            var characteristics = (await results.ReadAsync<TrollProfileCharacteristicRow>()).AsList();
            var talents = (await results.ReadAsync<TrollProfileTalentRow>()).AsList();
            var talentLevels = (await results.ReadAsync<TrollProfileTalentLevelRow>()).AsList();
            var bonusMaluses = (await results.ReadAsync<TrollProfileBonusMalusRow>()).AsList();
            var equipmentSnapshots = (await results.ReadAsync<TrollProfileEquipmentSnapshotRow>()).AsList();
            var equipment = (await results.ReadAsync<TrollProfileEquipmentRow>()).AsList();
            var flies = (await results.ReadAsync<TrollProfileFlyRow>()).AsList();
            var fliesSnapshots = (await results.ReadAsync<TrollProfileFlySnapshotRow>()).AsList();
            return profiles.Select(profile =>
                new TrollGroupProfile(
                    profile.UserId,
                    TrollProfileAssembler.Assemble(
                        profile,
                        characteristics.Where(row => row.UserId == profile.UserId),
                        talents.Where(row => row.UserId == profile.UserId),
                        talentLevels.Where(row => row.UserId == profile.UserId),
                        bonusMaluses.Where(row => row.UserId == profile.UserId),
                        equipmentSnapshots.Where(row => row.UserId == profile.UserId),
                        equipment.Where(row => row.UserId == profile.UserId),
                        flies.Where(row => row.UserId == profile.UserId),
                        fliesSnapshots.Where(row => row.UserId == profile.UserId))))
                .ToArray();
        }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            throw new GroupAccessDeniedException();
        }
    }

    public Task<IReadOnlyList<TrollGroupMember>> GetMembersAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken) =>
        QueryMembersAsync(groupId, viewerUserId, cancellationToken);

    public async Task<CreatedTrollGroupInvitation> CreateInvitationAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var inviteCode = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var createdAt = DateTime.UtcNow;
        var expiresAt = createdAt.AddHours(24);
        await ExecuteGroupOperationAsync(
            "dbo.TrollGroups_CreateInvitation",
            new
            {
                Id = id,
                GroupId = groupId,
                UserId = userId,
                InviteCodeHash = HashInviteCode(inviteCode),
                InviteCodeProtected = invitationProtector.Protect(inviteCode),
                CreatedAt = createdAt,
                ExpiresAt = expiresAt
            },
            cancellationToken);
        return new CreatedTrollGroupInvitation(id, inviteCode, expiresAt);
    }

    public async Task<IReadOnlyList<TrollGroupInvitation>> GetInvitationsAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            var invitations = await connection.QueryAsync<ProtectedTrollGroupInvitation>(
                new CommandDefinition(
                    "dbo.TrollGroups_GetInvitations",
                    new { GroupId = groupId, UserId = userId, Now = DateTime.UtcNow },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
            return invitations
                .Select(invitation => new TrollGroupInvitation(
                    invitation.Id,
                    invitation.CreatedAt,
                    invitation.ExpiresAt,
                    invitationProtector.Unprotect(invitation.InviteCodeProtected)))
                .ToArray();
        }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            throw new GroupAccessDeniedException();
        }
    }

    public Task DeleteInvitationAsync(
        Guid groupId,
        Guid invitationId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_DeleteInvitation",
            new { GroupId = groupId, InvitationId = invitationId, UserId = userId, Now = DateTime.UtcNow },
            cancellationToken);

    public Task RemoveMemberAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_RemoveMember",
            new { GroupId = groupId, MemberUserId = memberUserId, UserId = userId },
            cancellationToken);

    public Task LeaveAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        RemoveMemberAsync(groupId, userId, userId, cancellationToken);

    public Task SetMemberRoleAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        string role,
        CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_SetMemberRole",
            new { GroupId = groupId, MemberUserId = memberUserId, UserId = userId, Role = role },
            cancellationToken);

    public Task RenameAsync(Guid groupId, Guid userId, string name, CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_Rename",
            new { GroupId = groupId, UserId = userId, Name = name.Trim() },
            cancellationToken);

    public Task DeleteAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_Delete",
            new { GroupId = groupId, UserId = userId },
            cancellationToken);

    public Task TransferOwnershipAsync(
        Guid groupId,
        Guid newOwnerUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteGroupOperationAsync(
            "dbo.TrollGroups_TransferOwnership",
            new { GroupId = groupId, UserId = userId, NewOwnerUserId = newOwnerUserId },
            cancellationToken);

    private async Task<IReadOnlyList<TrollGroupMember>> QueryMembersAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            var members = await connection.QueryAsync<TrollGroupMember>(
                new CommandDefinition(
                    "dbo.TrollGroups_GetMembers",
                    new { GroupId = groupId, UserId = userId },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
            return members.AsList();
        }
        catch (SqlException exception) when (exception.Number == 50002)
        {
            throw new GroupAccessDeniedException();
        }
    }

    private async Task ExecuteGroupOperationAsync(
        string procedure,
        object parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    procedure,
                    parameters,
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number is 50002 or 50003)
        {
            throw new GroupAccessDeniedException();
        }
        catch (SqlException exception) when (exception.Number == 50004)
        {
            throw new GroupNotFoundException();
        }
        catch (SqlException exception) when (exception.Number == 50005)
        {
            throw new GroupMemberNotFoundException();
        }
    }

    private static string HashInviteCode(string inviteCode) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inviteCode.Trim())));

    private sealed record ProtectedTrollGroupInvitation(
        Guid Id,
        DateTime CreatedAt,
        DateTime ExpiresAt,
        string InviteCodeProtected);

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
