using System.Data;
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
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.TrollProfiles_GetByUserId",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        var profiles = (await results.ReadAsync<TrollProfileRow>()).AsList();
        if (profiles.Count == 0)
        {
            return null;
        }

        var characteristics = (await results.ReadAsync<TrollProfileCharacteristicRow>()).AsList();
        var talents = (await results.ReadAsync<TrollProfileTalentRow>()).AsList();
        var talentLevels = (await results.ReadAsync<TrollProfileTalentLevelRow>()).AsList();
        return TrollProfileAssembler.Assemble(profiles[0], characteristics, talents, talentLevels);
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
