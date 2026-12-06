using System.Data;
using System.Data.Common;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;
using TrollIt.Infrastructure.Storage;

namespace TrollIt.Infrastructure.Groups;

public sealed class SqlTrollHuntingGroupRepository(
    IConfiguration configuration,
    IDomainEventDispatcher eventDispatcher)
    : ITrollHuntingGroupRepository
{
    public async Task<IReadOnlyList<TrollHuntingGroup>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
            "dbo.TrollHuntingGroups_GetForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        var groups = (await results.ReadAsync<HuntingGroupRow>()).AsList();
        var sharingGroups = (await results.ReadAsync<SharingGroupRow>()).AsList();
        var trolls = (await results.ReadAsync<HuntingGroupTrollRow>()).AsList();

        return groups.Select(group => new TrollHuntingGroup(
            group.Id,
            group.Name,
            group.CreatedAt,
            group.Type,
            group.CanManage,
            sharingGroups
                .Where(sharingGroup => sharingGroup.HuntingGroupId == group.Id)
                .Select(sharingGroup => new HuntingGroupSharingGroup(
                    sharingGroup.GroupId,
                    sharingGroup.GroupName))
                .ToArray(),
            trolls
                .Where(troll => troll.HuntingGroupId == group.Id)
                .Select(troll => troll.UserId)
                .ToArray()))
            .ToArray();
    }

    public async Task ExecuteInTransactionAsync(
        Func<IHuntingGroupWriter, Task> work,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var writer = new HuntingGroupWriter(connection, transaction);
        await work(writer);

        await transaction.CommitAsync(cancellationToken);

        foreach (var group in writer.Touched)
        {
            await DispatchAndClearAsync(group, cancellationToken);
        }
    }

    public async Task<HuntingGroup?> FindAsync(Guid huntingGroupId, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        return await LoadAsync(connection, transaction, huntingGroupId, cancellationToken);
    }

    private static async Task<HuntingGroup> RequireAsync(
        SqlConnection connection,
        DbTransaction transaction,
        Guid huntingGroupId,
        CancellationToken cancellationToken) =>
        await LoadAsync(connection, transaction, huntingGroupId, cancellationToken)
        ?? throw new GroupNotFoundException();

    private static async Task<HuntingGroup?> LoadAsync(
        SqlConnection connection,
        DbTransaction transaction,
        Guid huntingGroupId,
        CancellationToken cancellationToken)
    {
        var header = await connection.QuerySingleOrDefaultAsync<HuntingGroupHeaderRow>(new CommandDefinition(
            """
            SELECT Id, Name, Type, CreatedByUserId, CreatedAt
            FROM dbo.TrollHuntingGroups WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id;
            """,
            new { Id = huntingGroupId },
            transaction,
            cancellationToken: cancellationToken));
        if (header is null)
        {
            return null;
        }

        var sharingGroupId = (await connection.QueryAsync<Guid>(new CommandDefinition(
            "SELECT GroupId FROM dbo.TrollHuntingGroupGroups WHERE HuntingGroupId = @Id;",
            new { Id = huntingGroupId },
            transaction,
            cancellationToken: cancellationToken))).Cast<Guid?>().FirstOrDefault();
        var trollUserIds = await connection.QueryAsync<Guid>(new CommandDefinition(
            "SELECT UserId FROM dbo.TrollHuntingGroupTrolls WHERE HuntingGroupId = @Id;",
            new { Id = huntingGroupId },
            transaction,
            cancellationToken: cancellationToken));

        return HuntingGroup.Restore(
            header.Id,
            header.Name,
            header.CreatedByUserId,
            header.CreatedAt,
            HuntingGroupTypeStorageCodes.Parse(header.Type),
            sharingGroupId,
            trollUserIds);
    }

    private static async Task<GroupMembershipSnapshot> LoadMembershipsAsync(
        SqlConnection connection,
        DbTransaction transaction,
        Guid userId,
        IReadOnlyCollection<Guid> trollUserIds,
        CancellationToken cancellationToken)
    {
        var rows = await connection.QueryAsync<MembershipRow>(new CommandDefinition(
            """
            SELECT GroupId, UserId, Role
            FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
            WHERE UserId = @UserId OR UserId IN @TrollUserIds;
            """,
            new { UserId = userId, TrollUserIds = trollUserIds.ToArray() },
            transaction,
            cancellationToken: cancellationToken));

        return new GroupMembershipSnapshot(rows.Select(row => new GroupMembership(
            row.GroupId,
            row.UserId,
            TrollGroupRoleStorageCodes.Parse(row.Role))));
    }

    private static async Task InsertLinkAsync(
        SqlConnection connection,
        DbTransaction transaction,
        HuntingGroup group,
        CancellationToken cancellationToken)
    {
        if (group.SharingGroupId is not { } sharingGroupId)
        {
            return;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT INTO dbo.TrollHuntingGroupGroups (HuntingGroupId, GroupId) VALUES (@HuntingGroupId, @GroupId);",
            new { HuntingGroupId = group.Id, GroupId = sharingGroupId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task InsertTrollsAsync(
        SqlConnection connection,
        DbTransaction transaction,
        HuntingGroup group,
        CancellationToken cancellationToken)
    {
        foreach (var trollUserId in group.TrollUserIds)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO dbo.TrollHuntingGroupTrolls (HuntingGroupId, UserId) VALUES (@HuntingGroupId, @UserId);",
                new { HuntingGroupId = group.Id, UserId = trollUserId },
                transaction,
                cancellationToken: cancellationToken));
        }
    }

    private async Task DispatchAndClearAsync(HuntingGroup group, CancellationToken cancellationToken)
    {
        await eventDispatcher.DispatchAsync(group.DomainEvents, cancellationToken);
        group.ClearDomainEvents();
    }

    private sealed class HuntingGroupWriter(SqlConnection connection, DbTransaction transaction) : IHuntingGroupWriter
    {
        public List<HuntingGroup> Touched { get; } = [];

        public Task<HuntingGroup> RequireAsync(Guid huntingGroupId, CancellationToken cancellationToken) =>
            SqlTrollHuntingGroupRepository.RequireAsync(connection, transaction, huntingGroupId, cancellationToken);

        public Task<GroupMembershipSnapshot> LoadMembershipsAsync(
            Guid userId,
            IReadOnlyCollection<Guid> trollUserIds,
            CancellationToken cancellationToken) =>
            SqlTrollHuntingGroupRepository.LoadMembershipsAsync(connection, transaction, userId, trollUserIds, cancellationToken);

        public async Task AddAsync(HuntingGroup group, CancellationToken cancellationToken)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO dbo.TrollHuntingGroups (Id, Name, Type, CreatedByUserId, CreatedAt)
                VALUES (@Id, @Name, @Type, @CreatedByUserId, @CreatedAt);
                """,
                new
                {
                    group.Id,
                    group.Name,
                    Type = group.Type.ToStorageValue(),
                    CreatedByUserId = group.CreatedByUserId,
                    group.CreatedAt
                },
                transaction,
                cancellationToken: cancellationToken));
            await InsertLinkAsync(connection, transaction, group, cancellationToken);
            await InsertTrollsAsync(connection, transaction, group, cancellationToken);
            Touched.Add(group);
        }

        public async Task SaveAsync(HuntingGroup group, CancellationToken cancellationToken)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                UPDATE dbo.TrollHuntingGroups SET Name = @Name WHERE Id = @Id;
                DELETE FROM dbo.TrollHuntingGroupGroups WHERE HuntingGroupId = @Id;
                DELETE FROM dbo.TrollHuntingGroupTrolls WHERE HuntingGroupId = @Id;
                """,
                new { Id = group.Id, group.Name },
                transaction,
                cancellationToken: cancellationToken));
            await InsertLinkAsync(connection, transaction, group, cancellationToken);
            await InsertTrollsAsync(connection, transaction, group, cancellationToken);
            Touched.Add(group);
        }

        public async Task RemoveAsync(HuntingGroup group, CancellationToken cancellationToken)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "DELETE FROM dbo.TrollHuntingGroups WHERE Id = @Id;",
                new { Id = group.Id },
                transaction,
                cancellationToken: cancellationToken));
            Touched.Add(group);
        }
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }

    private sealed record HuntingGroupHeaderRow(Guid Id, string Name, string Type, Guid CreatedByUserId, DateTime CreatedAt);

    private sealed record MembershipRow(Guid GroupId, Guid UserId, string Role);

    private sealed record HuntingGroupRow(Guid Id, string Name, DateTime CreatedAt, string Type, bool CanManage);

    private sealed record SharingGroupRow(Guid HuntingGroupId, Guid GroupId, string GroupName);

    private sealed record HuntingGroupTrollRow(Guid HuntingGroupId, Guid UserId);
}
