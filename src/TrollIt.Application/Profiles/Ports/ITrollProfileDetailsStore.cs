using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Profiles.Ports;

public interface ITrollProfileDetailsStore
{
    Task SaveBonusMalusesAsync(
        Guid userId,
        IReadOnlyList<TrollBonusMalus> bonusMaluses,
        CancellationToken cancellationToken);

    Task SaveFliesAsync(
        Guid userId,
        IReadOnlyList<TrollFly> flies,
        DateTime retrievedAt,
        CancellationToken cancellationToken);

    Task SaveEquipmentAsync(
        Guid userId,
        IReadOnlyList<TrollEquipment> equipment,
        DateTime retrievedAt,
        CancellationToken cancellationToken);
}
