using Microsoft.Extensions.DependencyInjection;
using TrollIt.Infrastructure.Auth;
using TrollIt.Infrastructure.Groups;
using TrollIt.Infrastructure.Mountyhall;
using TrollIt.Infrastructure.Profiles;

namespace TrollIt.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IUserRepository, SqlUserRepository>();
        services.AddSingleton<ITrollProfileRepository, SqlTrollProfileRepository>();
        services.AddSingleton<ITrollViewRepository, SqlTrollViewRepository>();
        services.AddSingleton<ITrollDiplomacyRepository, SqlTrollDiplomacyRepository>();
        services.AddSingleton<ITrollGroupRepository, SqlTrollGroupRepository>();
        services.AddSingleton<ITrollHuntingGroupRepository, SqlTrollHuntingGroupRepository>();
        services.AddSingleton<ITrollScriptCallCounter, SqlTrollScriptCallCounter>();
        services.AddHttpClient<ITrollProfileService, MountyhallProfileService>((serviceProvider, client) =>
        {
            var publicScriptBaseUrl = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()[
                    "Mountyhall:PublicScriptBaseUrl"]
                ?? throw new InvalidOperationException(
                    "The 'Mountyhall:PublicScriptBaseUrl' setting is not configured.");
            client.BaseAddress = new Uri(publicScriptBaseUrl, UriKind.Absolute);
        });
        services.AddHttpClient<ITrollViewService, MountyhallViewService>((serviceProvider, client) =>
        {
            var publicScriptBaseUrl = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()[
                    "Mountyhall:PublicScriptBaseUrl"]
                ?? throw new InvalidOperationException(
                    "The 'Mountyhall:PublicScriptBaseUrl' setting is not configured.");
            client.BaseAddress = new Uri(publicScriptBaseUrl, UriKind.Absolute);
        });
        return services;
    }
}
