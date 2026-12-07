using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Diplomacy.Ports;
using TrollIt.Application.Groups.Ports;
using TrollIt.Application.Views.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Application.ScriptCalls.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Infrastructure.Auth;
using TrollIt.Infrastructure.Groups;
using TrollIt.Infrastructure.Diplomacy;
using TrollIt.Infrastructure.Profiles;
using TrollIt.Infrastructure.ScriptCalls;
using TrollIt.Infrastructure.Views;

namespace TrollIt.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddSingleton<IAccountPasswordHasher, AspNetAccountPasswordHasher>();
        services.AddSingleton<IRestrictedPasswordProtector, DataProtectionRestrictedPasswordProtector>();
        services.AddSingleton<SqlUserRepository>();
        services.AddSingleton<IUserRepository>(sp => sp.GetRequiredService<SqlUserRepository>());
        services.AddSingleton<IRestrictedPasswordStore>(sp => sp.GetRequiredService<SqlUserRepository>());
        services.AddSingleton<ITrollProfileRepository, SqlTrollProfileRepository>();
        services.AddSingleton<ITrollProfileStore>(serviceProvider =>
            serviceProvider.GetRequiredService<ITrollProfileRepository>());
        services.AddSingleton<ITrollProfileDetailsStore>(serviceProvider =>
            serviceProvider.GetRequiredService<ITrollProfileRepository>());
        services.AddSingleton<ITrollViewRepository, SqlTrollViewRepository>();
        services.AddSingleton<ITrollDiplomacyRepository, SqlTrollDiplomacyRepository>();
        services.AddSingleton<IDomainEventDispatcher, LoggingDomainEventDispatcher>();
        services.AddSingleton<ITrollGroupRepository, SqlTrollGroupRepository>();
        services.AddSingleton<ISharedProfileAccess, GroupSharedProfileAccess>();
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
        services.AddTransient<ITrollProfileGateway>(serviceProvider =>
            serviceProvider.GetRequiredService<ITrollProfileService>());
        services.AddHttpClient<IPublicTrollDirectory, PublicTrollDirectory>((serviceProvider, client) =>
        {
            var publicFtpBaseUrl = serviceProvider
                .GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()[
                    "Mountyhall:PublicFtpBaseUrl"]
                ?? "https://ftp.mountyhall.com/";
            client.BaseAddress = new Uri(publicFtpBaseUrl, UriKind.Absolute);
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
