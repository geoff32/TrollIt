var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .WithDbGate()
    .WithLifetime(ContainerLifetime.Persistent);
var database = sql.AddDatabase("trollit");

var webApi = builder.AddDotnetProject("trollit-webapi", "../TrollIt.WebApi")
    .WithReference(database)
    .WaitFor(database);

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

builder.Build().Run();