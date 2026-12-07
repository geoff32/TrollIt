using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TrollIt.Application.Auth.UseCases;
using TrollIt.Application.Diplomacy.UseCases;
using TrollIt.Application.Profiles;
using TrollIt.Application.Profiles.UseCases;
using TrollIt.Application.ScriptCalls.UseCases;
using TrollIt.Application.Groups.UseCases;
using TrollIt.Application.Views.UseCases;

namespace TrollIt.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddTransient<RegisterAccountUseCase>();
        services.AddTransient<ImportMigrationAccountUseCase>();
        services.AddTransient<LoginUseCase>();
        services.AddTransient<ResetPasswordUseCase>();
        services.AddTransient<ChangePasswordUseCase>();
        services.AddTransient<UpdateRestrictedPasswordUseCase>();
        services.AddTransient<SharedProfileOwnerLocator>();
        services.AddTransient<TrollProfileOwnerResolver>();
        services.AddTransient<GetTrollProfileUseCase>();
        services.AddTransient<RefreshTrollProfileUseCase>();
        services.AddTransient<GetTrollDiplomacyUseCase>();
        services.AddTransient<ReplaceTrollDiplomacyUseCase>();
        services.AddTransient<GetScriptCallUsageUseCase>();
        services.AddTransient<UpdateScriptCallLimitsUseCase>();
        services.AddTransient<GetOwnTrollViewUseCase>();
        services.AddTransient<RefreshOwnTrollViewUseCase>();
        services.AddTransient<GetSharedTrollViewUseCase>();
        services.AddTransient<RefreshSharedTrollViewUseCase>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddTransient<CreateTrollHuntingGroupUseCase>();
        services.AddTransient<UpdateTrollHuntingGroupUseCase>();
        services.AddTransient<DeleteTrollHuntingGroupUseCase>();
        services.AddTransient<SetTrollGroupFavoriteUseCase>();
        services.AddTransient<JoinTrollGroupUseCase>();
        services.AddTransient<SetTrollGroupMemberRoleUseCase>();
        services.AddTransient<GetTrollGroupsUseCase>();
        services.AddTransient<CreateTrollGroupUseCase>();
        services.AddTransient<GetTrollGroupFavoriteUseCase>();
        services.AddTransient<GetTrollGroupProfilesUseCase>();
        services.AddTransient<GetSharedTrollProfilesUseCase>();
        services.AddTransient<GetTrollGroupMembersUseCase>();
        services.AddTransient<ManageTrollGroupInvitationsUseCase>();
        services.AddTransient<ManageTrollGroupMembershipUseCase>();
        services.AddTransient<ManageTrollGroupUseCase>();
        return services;
    }
}
