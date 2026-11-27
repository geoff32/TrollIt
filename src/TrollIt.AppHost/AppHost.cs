var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent);
var database = sql.AddDatabase("trollit");

var webApi = builder.AddDotnetProject("trollit-webapi", "../TrollIt.WebApi")
    .WithReference(database)
    .WaitFor(database);

builder.AddNextJsApp("trollit-web", "../TrollIt.Web")
    .WithExternalHttpEndpoints()
    .WithReference(webApi)
    .WithEnvironment("TROLLIT_API_URL", webApi.GetEndpoint("http"))
    .WaitFor(webApi);

builder.Build().Run();