using Microsoft.Extensions.DependencyInjection;
using TrollIt.Infrastructure.Auth;

namespace TrollIt.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IUserRepository, SqlUserRepository>();
        return services;
    }
}
