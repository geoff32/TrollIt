using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

// Positionné par les tests d'intégration (TrollIt__IntegrationTests=true) : pas de DbGate ni de trollit-web.
var isIntegrationTests = builder.Configuration.GetValue<bool>("TrollIt:IntegrationTests");

var databaseName = "trollit";
var sql = builder.AddSqlServer("sql")
    .WithDataVolume()
    .WithLifetime(ContainerLifetime.Persistent);
if (!isIntegrationTests)
{
    sql.WithDbGate();
}
var database = sql.AddDatabase(databaseName)
    .WithCreationScript(CreateDatabaseScript(databaseName));

var dataProtectionKeysPath = Path.Combine(
    builder.AppHostDirectory,
    ".aspire",
    "data-protection-keys");
var mountyhallMock = builder.AddDotnetProject("trollit-mountyhall-mock", "../../tools/TrollIt.MountyhallMock")
    .WithHttpsEndpoint(name: "https");
var mountyhallMockUrl = mountyhallMock.GetEndpoint("https");

var webApi = builder.AddDotnetProject("trollit-webapi", "../TrollIt.WebApi")
    .WithReference(database)
    .WithEnvironment("DataProtection__KeysPath", dataProtectionKeysPath)
    .WithEnvironment("Mountyhall__PublicScriptBaseUrl", ReferenceExpression.Create($"{mountyhallMockUrl}/"))
    .WithEnvironment("Mountyhall__PublicFtpBaseUrl", ReferenceExpression.Create($"{mountyhallMockUrl}/"))
    .WaitFor(database)
    .WaitFor(mountyhallMock);

if (!isIntegrationTests)
{
#pragma warning disable ASPIRECERTIFICATES001
    builder.AddNextJsApp("trollit-web", "../TrollIt.Web")
        .WithHttpsDeveloperCertificate()
        .WithHttpsCertificateConfiguration(context =>
        {
            context.Arguments.Add("--experimental-https");
            context.Arguments.Add("--experimental-https-cert");
            context.Arguments.Add(context.CertificatePath);
            context.Arguments.Add("--experimental-https-key");
            context.Arguments.Add(context.KeyPath);
            return Task.CompletedTask;
        })
        .WithDeveloperCertificateTrust(true)
#pragma warning restore ASPIRECERTIFICATES001
        .WithHttpsEndpoint()
        .WithReference(webApi)
        .WithEnvironment("TROLLIT_API_URL", webApi.GetEndpoint("http"))
        .WaitFor(webApi)
        .WithOtlpExporter();
}

await builder.Build().RunAsync();

static string CreateDatabaseScript(string databaseName)
{
    var batches = new List<string>
    {
        $"""
        IF (DB_ID(N'{databaseName}') IS NULL)
            CREATE DATABASE [{databaseName}];
        """,
        $"USE [{databaseName}];"
    };

    var scriptsRoot = Path.Combine(AppContext.BaseDirectory, "database", "sqlserver", "scripts");
    foreach (var directory in new[] { "schema", "procedures" })
    {
        var scriptDirectory = Path.Combine(scriptsRoot, directory);
        var scripts = Directory.GetFiles(scriptDirectory, "*.sql")
            .Order(StringComparer.Ordinal)
            .ToArray();
        if (scripts.Length == 0)
        {
            throw new InvalidOperationException(
                $"No SQL Server scripts were found in '{scriptDirectory}'.");
        }

        batches.AddRange(scripts.Select(File.ReadAllText));
    }

    return string.Join($"{Environment.NewLine}GO{Environment.NewLine}", batches);
}