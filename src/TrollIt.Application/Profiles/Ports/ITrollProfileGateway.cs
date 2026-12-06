using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Profiles.Ports;

/// <summary>Fetches troll data from MountyHall, authenticated with the restricted password.</summary>
public interface ITrollProfileGateway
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
