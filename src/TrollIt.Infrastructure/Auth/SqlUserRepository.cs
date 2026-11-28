using System.Data;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;

namespace TrollIt.Infrastructure.Auth;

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
        try
        {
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
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new UserAlreadyExistsException(exception);
        }
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
