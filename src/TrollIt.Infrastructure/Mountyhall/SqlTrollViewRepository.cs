using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Mountyhall;

public sealed class SqlTrollViewRepository(IConfiguration configuration) : ITrollViewRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<TrollView?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<TrollViewRow>(new CommandDefinition(
            "dbo.TrollViews_GetByUserId",
            new { UserId = userId },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));

        return row is null
            ? null
            : JsonSerializer.Deserialize<TrollView>(row.ViewJson, JsonOptions)
              ?? throw new JsonException("The stored troll view is empty.");
    }

    public async Task SaveAsync(Guid userId, TrollView view, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollViews_Save",
            new
            {
                UserId = userId,
                ViewJson = JsonSerializer.Serialize(view, JsonOptions),
                RetrievedAt = view.RetrievedAt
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

    private sealed record TrollViewRow(string ViewJson);
}
