using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Mountyhall;

public sealed class SqlTrollScriptCallCounter(IConfiguration configuration) : ITrollScriptCallCounter
{
    public async Task IncrementAsync(
        string trollNumber,
        string scriptName,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollScriptCalls_Increment",
            new { TrollNumber = trollNumber, ScriptName = scriptName },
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
