using TrollIt.Application.Auth;
using TrollIt.Application.Auth.Ports;
using TrollIt.Application.Profiles.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Profiles.UseCases;

public sealed record RefreshedFlies(IReadOnlyList<TrollFly> Flies, DateTime RetrievedAt);

public sealed record RefreshedEquipment(IReadOnlyList<TrollEquipment> Equipment, DateTime RetrievedAt);

public sealed class RefreshTrollProfileUseCase(
    TrollProfileOwnerResolver ownerResolver,
    ITrollProfileGateway trollProfiles,
    ITrollProfileStore profileStore,
    ITrollProfileDetailsStore detailsStore,
    IRestrictedPasswordProtector restrictedPasswordProtector,
    IRestrictedPasswordStore restrictedPasswordStore,
    TimeProvider timeProvider)
{
    public async Task<TrollProfile?> RefreshProfileAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int? trollId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerResolver.ResolveAsync(viewerUserId, viewerTrollNumber, trollId, cancellationToken);
        var refreshed = await trollProfiles.GetProfileAsync(
            owner.TrollNumber.Value,
            await UnprotectAsync(owner, cancellationToken),
            cancellationToken);

        await profileStore.SaveAsync(owner.Id, refreshed, cancellationToken);
        return await profileStore.GetByUserIdAsync(owner.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<TrollBonusMalus>> RefreshBonusMalusesAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int? trollId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerResolver.ResolveAsync(viewerUserId, viewerTrollNumber, trollId, cancellationToken);
        var bonusMaluses = await trollProfiles.GetBonusMalusesAsync(
            owner.TrollNumber.Value,
            await UnprotectAsync(owner, cancellationToken),
            cancellationToken);

        await EnsureProfileExistsAsync(owner.Id, cancellationToken);
        await detailsStore.SaveBonusMalusesAsync(owner.Id, bonusMaluses, cancellationToken);
        return bonusMaluses;
    }

    public async Task<RefreshedFlies> RefreshFliesAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int? trollId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerResolver.ResolveAsync(viewerUserId, viewerTrollNumber, trollId, cancellationToken);
        var flies = await trollProfiles.GetFliesAsync(owner.TrollNumber.Value, await UnprotectAsync(owner, cancellationToken), cancellationToken);

        var retrievedAt = timeProvider.GetUtcNow().UtcDateTime;
        await EnsureProfileExistsAsync(owner.Id, cancellationToken);
        await detailsStore.SaveFliesAsync(owner.Id, flies, retrievedAt, cancellationToken);
        return new RefreshedFlies(flies, retrievedAt);
    }

    public async Task<RefreshedEquipment> RefreshEquipmentAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int? trollId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerResolver.ResolveAsync(viewerUserId, viewerTrollNumber, trollId, cancellationToken);
        var equipment = await trollProfiles.GetEquipmentAsync(owner.TrollNumber.Value, await UnprotectAsync(owner, cancellationToken), cancellationToken);

        var retrievedAt = timeProvider.GetUtcNow().UtcDateTime;
        await EnsureProfileExistsAsync(owner.Id, cancellationToken);
        await detailsStore.SaveEquipmentAsync(owner.Id, equipment, retrievedAt, cancellationToken);
        return new RefreshedEquipment(equipment, retrievedAt);
    }

    private async Task EnsureProfileExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await profileStore.GetByUserIdAsync(userId, cancellationToken) is null)
        {
            throw new ProfileOwnerNotFoundException();
        }
    }

    private async Task<string> UnprotectAsync(UserAccount owner, CancellationToken cancellationToken)
    {
        var protectedValue = await restrictedPasswordStore.FindProtectedAsync(owner.Id, cancellationToken)
            ?? throw new AccountNotFoundException();
        return restrictedPasswordProtector.Unprotect(protectedValue);
    }
}
