using TrollIt.Domain.Diplomacy;

namespace TrollIt.Application.Diplomacy.Ports;

public interface ITrollDiplomacyRepository
{
    Task<IReadOnlyList<TrollDiplomacyRelation>> GetForUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task ReplaceForUserAsync(
        Guid userId,
        IReadOnlyList<TrollDiplomacyRelation> relations,
        CancellationToken cancellationToken);
}
