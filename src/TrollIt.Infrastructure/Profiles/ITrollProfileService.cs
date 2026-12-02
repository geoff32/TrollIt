namespace TrollIt.Infrastructure.Profiles;

public interface ITrollProfileService
{
    Task<TrollProfile> GetProfileAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollBonusMalus>> GetBonusMalusesAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollFly>> GetFliesAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollEquipment>> GetEquipmentAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);
}
