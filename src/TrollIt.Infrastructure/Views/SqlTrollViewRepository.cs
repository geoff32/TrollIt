using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Views;

namespace TrollIt.Infrastructure.Views;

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

        if (row is null)
        {
            return null;
        }

        var view = JsonSerializer.Deserialize<TrollView>(row.ViewJson, JsonOptions)
            ?? throw new JsonException("The stored troll view is empty.");

        // Views cached before MapPosition existed have no positions: treat them as a cache miss.
        if (view.Origin.Position is null || view.Entities.Any(entity => entity.Position is null))
        {
            return null;
        }

        return view;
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
