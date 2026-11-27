using Dapper;
using Microsoft.Data.SqlClient;

namespace TrollIt.WebApi.Auth;

public sealed class DatabaseInitializer(IConfiguration configuration)
{
    private static readonly string[] ScriptDirectories = ["schema", "procedures"];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        var scriptsRoot = Path.Combine(AppContext.BaseDirectory, "database", "sqlserver", "scripts");
        foreach (var directory in ScriptDirectories)
        {
            var scriptDirectory = Path.Combine(scriptsRoot, directory);
            if (!Directory.Exists(scriptDirectory))
            {
                throw new DirectoryNotFoundException(
                    $"The SQL Server script directory '{scriptDirectory}' was not found.");
            }

            var scripts = Directory.GetFiles(scriptDirectory, "*.sql")
                .Order(StringComparer.Ordinal)
                .ToArray();
            if (scripts.Length == 0)
            {
                throw new InvalidOperationException(
                    $"No SQL Server scripts were found in '{scriptDirectory}'.");
            }

            foreach (var scriptPath in scripts)
            {
                var script = await File.ReadAllTextAsync(scriptPath, cancellationToken);
                await connection.ExecuteAsync(new CommandDefinition(
                    script,
                    cancellationToken: cancellationToken));
            }
        }
    }
}
