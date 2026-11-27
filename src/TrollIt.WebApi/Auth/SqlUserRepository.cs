using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace TrollIt.WebApi.Auth;

public sealed class SqlUserRepository(IConfiguration configuration) : IUserRepository
{
    public async Task<UserRecord?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserRecord>(
            new CommandDefinition(
                "dbo.Users_GetByNormalizedEmail",
                new { NormalizedEmail = normalizedEmail },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task CreateAsync(
        UserRecord user,
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(
            new CommandDefinition(
                "dbo.Users_Create",
                new
                {
                    user.Id,
                    user.Email,
                    NormalizedEmail = normalizedEmail,
                    user.DisplayName,
                    user.PasswordHash,
                    user.CreatedAt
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
