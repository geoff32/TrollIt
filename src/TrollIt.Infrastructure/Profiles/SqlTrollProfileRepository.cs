using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Profiles;

public sealed class SqlTrollProfileRepository(IConfiguration configuration) : ITrollProfileRepository
{
    public async Task<TrollProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var profileJson = await connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(
                "dbo.TrollProfiles_GetByUserId",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        return profileJson is null
            ? null
            : JsonSerializer.Deserialize<TrollProfile>(profileJson, JsonSerializerOptions.Web)
              ?? throw new JsonException("The stored troll profile is empty.");
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
