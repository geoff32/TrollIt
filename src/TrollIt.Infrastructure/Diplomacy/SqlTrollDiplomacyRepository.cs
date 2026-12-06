using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TrollIt.Application.Diplomacy.Ports;
using TrollIt.Domain.Diplomacy;
using TrollIt.Infrastructure.Storage;

namespace TrollIt.Infrastructure.Diplomacy;

public sealed class SqlTrollDiplomacyRepository(IConfiguration configuration) : ITrollDiplomacyRepository
{
    public async Task<IReadOnlyList<TrollDiplomacyRelation>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var rows = await connection.QueryAsync<DiplomacyRelationRow>(new CommandDefinition(
            "dbo.TrollDiplomacy_GetForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return rows
            .Select(row => new TrollDiplomacyRelation(
                DiplomacyStorageCodes.ParseTargetType(row.TargetType),
                row.TargetId,
                DiplomacyStorageCodes.ParseRelation(row.Relation)))
            .ToArray();
    }

    public async Task ReplaceForUserAsync(
        Guid userId,
        IReadOnlyList<TrollDiplomacyRelation> relations,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollDiplomacy_ReplaceForUser",
            new
            {
                UserId = userId,
                RelationsJson = JsonSerializer.Serialize(relations
                    .Select(relation => new DiplomacyRelationRow(
                        relation.TargetType.ToCode(),
                        relation.TargetId,
                        relation.Relation.ToCode())))
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }

    // Storage format used by the dbo.TrollDiplomacy_* stored procedures.
    private sealed record DiplomacyRelationRow(string TargetType, int TargetId, string Relation);
}
