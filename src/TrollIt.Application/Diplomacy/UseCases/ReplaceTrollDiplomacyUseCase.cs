using TrollIt.Application.Diplomacy.Ports;
using TrollIt.Domain.Diplomacy;

namespace TrollIt.Application.Diplomacy.UseCases;

public sealed class ReplaceTrollDiplomacyUseCase(ITrollDiplomacyRepository diplomacy)
{
    public async Task ExecuteAsync(
        Guid userId,
        IReadOnlyList<TrollDiplomacyRelation>? relations,
        CancellationToken cancellationToken)
    {
        var validated = TrollDiplomacy.Replace(relations);

        await diplomacy.ReplaceForUserAsync(userId, validated.Relations, cancellationToken);
    }
}
