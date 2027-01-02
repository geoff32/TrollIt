using System.Diagnostics;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Data.SqlClient;
using Xunit;

namespace TrollIt.WebApi.Tests;

/// <summary>
/// Starts the real AppHost (SQL Server container, Mountyhall mock, Web API) once per test collection.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string ApiResourceName = "trollit-webapi";
    private const string SqlResourceName = "sql";
    private const string DatabaseResourceName = "trollit";
    private const string IntegrationTestsVariable = "TrollIt__IntegrationTests";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(5);

    private DistributedApplication? _app;
    private string? _sqlVolumeName;

    public HttpClient ApiClient { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        // Lu par l'AppHost : exclut DbGate et trollit-web des tests d'intégration.
        Environment.SetEnvironmentVariable(IntegrationTestsVariable, "true");
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TrollIt_AppHost>();

        var sql = builder.Resources.Single(resource => resource.Name == SqlResourceName);
        _sqlVolumeName = $"trollit-tests-sql-{Guid.NewGuid():N}";
        sql.Annotations.Remove(sql.Annotations.OfType<ContainerLifetimeAnnotation>().Single());
        sql.Annotations.Add(new ContainerLifetimeAnnotation { Lifetime = ContainerLifetime.Session });
        foreach (var mount in sql.Annotations.OfType<ContainerMountAnnotation>().Where(mount => mount.Type == ContainerMountType.Volume).ToList())
        {
            sql.Annotations.Remove(mount);
        }
        sql.Annotations.Add(new ContainerMountAnnotation(_sqlVolumeName, "/var/opt/mssql", ContainerMountType.Volume, false));

        _app = await builder.BuildAsync();
        await _app.StartAsync();

        using var startup = new CancellationTokenSource(StartupTimeout);
        await _app.ResourceNotifications.WaitForResourceHealthyAsync(ApiResourceName, startup.Token);

        ApiClient = _app.CreateHttpClient(ApiResourceName, "http");
    }

    /// <summary>
    /// Clears the Mountyhall script call events so that the per-troll 24-hour quotas do not
    /// leak from one test to another over the shared database.
    /// </summary>
    public async Task ResetScriptCallUsageAsync()
    {
        var connectionString = await _app!.GetConnectionStringAsync(DatabaseResourceName);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("DELETE FROM dbo.TrollScriptCallEvents;", connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        ApiClient?.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        Environment.SetEnvironmentVariable(IntegrationTestsVariable, null);

        if (_sqlVolumeName is not null)
        {
            var containerIds = await DockerAsync("ps", "-aq", "--filter", $"volume={_sqlVolumeName}");
            foreach (var containerId in containerIds.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                await DockerAsync("rm", "-f", containerId);
            }

            await DockerAsync("volume", "rm", "-f", _sqlVolumeName);
        }
    }

    private static async Task<string> DockerAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("docker") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api integration";
}
