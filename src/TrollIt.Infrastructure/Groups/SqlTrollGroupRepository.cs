using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;
using TrollIt.Infrastructure.Profiles;
using TrollIt.Infrastructure.Storage;

namespace TrollIt.Infrastructure.Groups;

public sealed class SqlTrollGroupRepository(
    IConfiguration configuration,
    IDataProtectionProvider dataProtectionProvider,
    IDomainEventDispatcher eventDispatcher,
    TimeProvider timeProvider) : ITrollGroupRepository
{
    private readonly IDataProtector invitationProtector =
        dataProtectionProvider.CreateProtector("TrollIt.GroupInvitations");

    public async Task<IReadOnlyList<TrollGroupSummary>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var groups = await connection.QueryAsync<TrollGroupSummary>(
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
        await connection.ExecuteAsync(
            new CommandDefinition(
                "dbo.TrollUserGroupFavorites_Set",
                new { UserId = userId, Type = type, Id = id },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task<GroupMembershipSnapshot> GetMembershipsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var rows = await connection.QueryAsync<MembershipRow>(new CommandDefinition(
            """
            SELECT GroupId, UserId, Role
            FROM dbo.TrollGroupMembers
            WHERE UserId = @UserId;
            """,
            new { UserId = userId },
            cancellationToken: cancellationToken));

        return new GroupMembershipSnapshot(rows.Select(row => new GroupMembership(
            row.GroupId,
            row.UserId,
            TrollGroupRoleStorageCodes.Parse(row.Role))));
    }

    private sealed record MembershipRow(Guid GroupId, Guid UserId, string Role);

    public async Task<TrollGroupSummary> CreateAsync(
        Guid userId,
        string name,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var createdAt = timeProvider.GetUtcNow().UtcDateTime;
        var group = TrollGroup.Create(id, name, userId, createdAt);
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(
            new CommandDefinition(
                "dbo.TrollGroups_Create",
                new { Id = id, Name = group.Name, CreatedByUserId = userId, CreatedAt = createdAt },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        await eventDispatcher.DispatchAsync(group.DomainEvents, cancellationToken);
        group.ClearDomainEvents();
        return new TrollGroupSummary(id, group.Name!, createdAt, "owner");
    }

    public async Task<Guid?> FindGroupIdByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT GroupId FROM dbo.TrollGroupInvitations WHERE InviteCodeHash = @InviteCodeHash;",
            new { InviteCodeHash = HashInviteCode(inviteCode) },
            cancellationToken: cancellationToken));
    }

    public async Task JoinAsync(Guid groupId, Guid userId, string inviteCode, CancellationToken cancellationToken)
    {
        var inviteCodeHash = HashInviteCode(inviteCode);
        var joinedAt = timeProvider.GetUtcNow().UtcDateTime;
        await ExecuteAggregateOperationAsync(
            groupId,
            group => group.Join(userId, inviteCodeHash, joinedAt),
            "dbo.TrollGroups_Join",
            new { GroupId = groupId, UserId = userId, JoinedAt = joinedAt },
            cancellationToken);
    }

    public async Task<IReadOnlyList<IReadOnlyCollection<Guid>>> GetViewerGroupMembersAsync(
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var rows = await connection.QueryAsync<(Guid GroupId, Guid UserId)>(new CommandDefinition(
            """
            SELECT GroupId, UserId FROM dbo.TrollGroupMembers
            WHERE GroupId IN (SELECT GroupId FROM dbo.TrollGroupMembers WHERE UserId = @ViewerUserId);
            """,
            new { ViewerUserId = viewerUserId },
            cancellationToken: cancellationToken));

        return rows
            .GroupBy(row => row.GroupId, row => row.UserId)
            .Select(group => (IReadOnlyCollection<Guid>)group.ToList())
            .ToList();
    }

    public async Task<IReadOnlyList<TrollGroupProfile>> GetProfilesAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        await EnsureCanViewAsync(groupId, viewerUserId, cancellationToken);
        await using var connection = CreateConnection();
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

    public async Task<IReadOnlyList<TrollGroupMember>> GetMembersAsync(
        Guid groupId,
        Guid viewerUserId,
        CancellationToken cancellationToken)
    {
        await EnsureCanViewAsync(groupId, viewerUserId, cancellationToken);
        return await QueryMembersAsync(groupId, viewerUserId, cancellationToken);
    }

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
        var invitation = GroupInvitation.Issue(id, HashInviteCode(inviteCode), timeProvider.GetUtcNow().UtcDateTime);
        await ExecuteAggregateOperationAsync(
            groupId,
            group => group.AddInvitation(userId, invitation),
            "dbo.TrollGroups_CreateInvitation",
            new
            {
                invitation.Id,
                GroupId = groupId,
                UserId = userId,
                invitation.InviteCodeHash,
                InviteCodeProtected = invitationProtector.Protect(inviteCode),
                invitation.CreatedAt,
                invitation.ExpiresAt
            },
            cancellationToken);
        return new CreatedTrollGroupInvitation(id, inviteCode, invitation.ExpiresAt);
    }

    public async Task<IReadOnlyList<TrollGroupInvitation>> GetInvitationsAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        (await LoadAsync(connection, groupId, null, cancellationToken)).EnsureCanManageInvitations(userId);

        var invitations = await connection.QueryAsync<ProtectedTrollGroupInvitation>(
            new CommandDefinition(
                "dbo.TrollGroups_GetInvitations",
                new { GroupId = groupId, UserId = userId, Now = timeProvider.GetUtcNow().UtcDateTime },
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

    public Task DeleteInvitationAsync(
        Guid groupId,
        Guid invitationId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        return ExecuteAggregateOperationAsync(
            groupId,
            group => group.RevokeInvitation(userId, invitationId),
            "dbo.TrollGroups_DeleteInvitation",
            new { GroupId = groupId, InvitationId = invitationId, UserId = userId },
            cancellationToken);
    }

    public Task RemoveMemberAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteAggregateOperationAsync(
            groupId,
            group => group.RemoveMember(userId, memberUserId),
            "dbo.TrollGroups_RemoveMember",
            new { GroupId = groupId, MemberUserId = memberUserId, UserId = userId },
            cancellationToken);

    public Task LeaveAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        ExecuteAggregateOperationAsync(
            groupId,
            group => group.Leave(userId),
            "dbo.TrollGroups_RemoveMember",
            new { GroupId = groupId, MemberUserId = userId, UserId = userId },
            cancellationToken);

    public Task SetMemberRoleAsync(
        Guid groupId,
        Guid memberUserId,
        Guid userId,
        TrollGroupRole role,
        CancellationToken cancellationToken) =>
        ExecuteAggregateOperationAsync(
            groupId,
            group => group.SetMemberRole(userId, memberUserId, role),
            "dbo.TrollGroups_SetMemberRole",
            new { GroupId = groupId, MemberUserId = memberUserId, UserId = userId, Role = role.ToStorageValue() },
            cancellationToken);

    public Task RenameAsync(Guid groupId, Guid userId, string name, CancellationToken cancellationToken)
    {
        var normalizedName = GroupName.Normalize(name);
        return ExecuteAggregateOperationAsync(
            groupId,
            group => group.Rename(userId, normalizedName),
            "dbo.TrollGroups_Rename",
            new { GroupId = groupId, UserId = userId, Name = normalizedName },
            cancellationToken);
    }

    public Task DeleteAsync(Guid groupId, Guid userId, CancellationToken cancellationToken) =>
        ExecuteAggregateOperationAsync(
            groupId,
            group => group.Delete(userId),
            "dbo.TrollGroups_Delete",
            new { GroupId = groupId, UserId = userId },
            cancellationToken);

    public Task TransferOwnershipAsync(
        Guid groupId,
        Guid newOwnerUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteAggregateOperationAsync(
            groupId,
            group => group.TransferOwnership(userId, newOwnerUserId),
            "dbo.TrollGroups_TransferOwnership",
            new { GroupId = groupId, UserId = userId, NewOwnerUserId = newOwnerUserId },
            cancellationToken);

    private async Task<IReadOnlyList<TrollGroupMember>> QueryMembersAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var members = await connection.QueryAsync<TrollGroupMember>(
            new CommandDefinition(
                "dbo.TrollGroups_GetMembers",
                new { GroupId = groupId, UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        return members.AsList();
    }

    private async Task ExecuteAggregateOperationAsync(
        Guid groupId,
        Action<TrollGroup> operation,
        string procedure,
        object parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var group = await LoadAsync(connection, groupId, transaction, cancellationToken);

        operation(group);

        await connection.ExecuteAsync(
            new CommandDefinition(
                procedure,
                parameters,
                transaction,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);

        await eventDispatcher.DispatchAsync(group.DomainEvents, cancellationToken);
        group.ClearDomainEvents();
    }

    private async Task EnsureCanViewAsync(Guid groupId, Guid viewerUserId, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        (await LoadAsync(connection, groupId, null, cancellationToken)).EnsureCanView(viewerUserId);
    }

    private static async Task<TrollGroup> LoadAsync(
        SqlConnection connection,
        Guid groupId,
        IDbTransaction? transaction,
        CancellationToken cancellationToken)
    {
        var name = await connection.QuerySingleOrDefaultAsync<string?>(
            new CommandDefinition(
                "SELECT Name FROM dbo.TrollGroups WITH (UPDLOCK, HOLDLOCK) WHERE Id = @GroupId;",
                new { GroupId = groupId },
                transaction,
                cancellationToken: cancellationToken));

        var memberships = await connection.QueryAsync<LoadedMembershipRow>(
            new CommandDefinition(
                "SELECT UserId, Role FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK) WHERE GroupId = @GroupId;",
                new { GroupId = groupId },
                transaction,
                cancellationToken: cancellationToken));

        var invitations = await connection.QueryAsync<InvitationRow>(
            new CommandDefinition(
                "SELECT Id, InviteCodeHash, CreatedAt, ExpiresAt FROM dbo.TrollGroupInvitations WHERE GroupId = @GroupId;",
                new { GroupId = groupId },
                transaction,
                cancellationToken: cancellationToken));

        if (name is null)
        {
            return TrollGroup.Absent(groupId);
        }

        return TrollGroup.Restore(
            groupId,
            name,
            memberships.Select(row => new KeyValuePair<Guid, TrollGroupRole>(
                row.UserId,
                TrollGroupRoleStorageCodes.Parse(row.Role))),
            invitations.Select(row => new GroupInvitation(row.Id, row.InviteCodeHash, row.CreatedAt, row.ExpiresAt)));
    }

    private async Task ExecuteGroupOperationAsync(
        string procedure,
        object parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(
            new CommandDefinition(
                procedure,
                parameters,
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    private static string HashInviteCode(string inviteCode) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(inviteCode.Trim())));

    private sealed record LoadedMembershipRow(Guid UserId, string Role);

    private sealed record InvitationRow(Guid Id, string InviteCodeHash, DateTime CreatedAt, DateTime ExpiresAt);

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
