using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Groups;

public sealed class SqlTrollHuntingGroupRepository(IConfiguration configuration)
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

    public async Task<Guid> CreateAsync(
        Guid userId,
        string name,
        IReadOnlyList<Guid> groupIds,
        IReadOnlyList<Guid> trollUserIds,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        await ExecuteAsync(
            "dbo.TrollHuntingGroups_Create",
            new
            {
                Id = id,
                UserId = userId,
                Name = name.Trim(),
                GroupIdsJson = JsonSerializer.Serialize(groupIds),
                TrollUserIdsJson = JsonSerializer.Serialize(trollUserIds),
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);
        return id;
    }

    public Task UpdateAsync(
        Guid huntingGroupId,
        Guid userId,
        string name,
        IReadOnlyList<Guid> groupIds,
        IReadOnlyList<Guid> trollUserIds,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            "dbo.TrollHuntingGroups_Update",
            new
            {
                HuntingGroupId = huntingGroupId,
                UserId = userId,
                Name = name.Trim(),
                GroupIdsJson = JsonSerializer.Serialize(groupIds),
                TrollUserIdsJson = JsonSerializer.Serialize(trollUserIds)
            },
            cancellationToken);

    public Task DeleteAsync(
        Guid huntingGroupId,
        Guid userId,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            "dbo.TrollHuntingGroups_Delete",
            new { HuntingGroupId = huntingGroupId, UserId = userId },
            cancellationToken);

    private async Task ExecuteAsync(
        string procedure,
        object parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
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
        catch (SqlException exception) when (exception.Number == 50006)
        {
            throw new InvalidHuntingGroupException();
        }
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }

    private sealed record HuntingGroupRow(Guid Id, string Name, DateTime CreatedAt, string Type, bool CanManage);

    private sealed record SharingGroupRow(Guid HuntingGroupId, Guid GroupId, string GroupName);

    private sealed record HuntingGroupTrollRow(Guid HuntingGroupId, Guid UserId);
}
