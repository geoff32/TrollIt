using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Mountyhall;

public sealed class SqlTrollDiplomacyRepository(IConfiguration configuration) : ITrollDiplomacyRepository
{
    public async Task<IReadOnlyList<TrollDiplomacyRelation>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var relations = await connection.QueryAsync<TrollDiplomacyRelation>(new CommandDefinition(
            "dbo.TrollDiplomacy_GetForUser",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
        return relations.AsList();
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
                RelationsJson = JsonSerializer.Serialize(relations)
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
}
