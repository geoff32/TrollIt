using System.Data;
using System.Linq;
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
        var category = TrollScriptCallCategories.GetCategory(scriptName);
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "dbo.TrollScriptCalls_Increment",
                new { TrollNumber = trollNumber, ScriptName = scriptName, Category = category.ToString() },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number == 51001)
        {
            throw new TrollScriptCallLimitExceededException(category);
        }
    }

    public async Task<TrollScriptCallUsage> GetUsageAsync(
        string trollNumber,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var rows = (await connection.QueryAsync<UsageRow>(new CommandDefinition(
            "dbo.TrollScriptCalls_GetUsage",
            new { TrollNumber = trollNumber },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken))).AsList();

        var categories = rows.ToDictionary(row => Enum.Parse<TrollScriptCallCategory>(row.Category));
        var dynamic = categories[TrollScriptCallCategory.Dynamic];
        var staticScripts = categories[TrollScriptCallCategory.Static];
        var counters = categories[TrollScriptCallCategory.Counters];
        return new TrollScriptCallUsage(
            new TrollScriptCallCategoryUsage(dynamic.CallsLast24Hours, dynamic.Limit),
            new TrollScriptCallCategoryUsage(staticScripts.CallsLast24Hours, staticScripts.Limit),
            new TrollScriptCallCategoryUsage(counters.CallsLast24Hours, counters.Limit),
            new TrollScriptCallLimits(dynamic.Limit, staticScripts.Limit, counters.Limit));
    }

    public async Task SetLimitsAsync(
        string trollNumber,
        TrollScriptCallLimits limits,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollScriptCallLimits_Set",
            new
            {
                TrollNumber = trollNumber,
                limits.DynamicLimit,
                limits.StaticLimit,
                limits.CounterLimit
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private sealed record UsageRow(string Category, long CallsLast24Hours, int Limit);

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
