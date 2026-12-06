using TrollIt.Application.Diplomacy.Ports;
using TrollIt.Domain.Diplomacy;

namespace TrollIt.Application.Diplomacy.UseCases;

public sealed class GetTrollDiplomacyUseCase(ITrollDiplomacyRepository diplomacy)
{
    public Task<IReadOnlyList<TrollDiplomacyRelation>> GetCustomRelationsAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        diplomacy.GetForUserAsync(userId, cancellationToken);
}
