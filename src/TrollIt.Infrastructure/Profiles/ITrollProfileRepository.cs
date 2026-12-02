namespace TrollIt.Infrastructure.Profiles;

public interface ITrollProfileRepository
{
    Task<TrollProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveAsync(Guid userId, TrollProfile profile, CancellationToken cancellationToken);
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
