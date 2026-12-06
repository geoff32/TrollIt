using TrollIt.Domain.Diplomacy;
using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.Ports;

public interface IPublicTrollDirectory
{
    Task<TrollView?> EnrichWithPublicTrollDetailsAsync(
        TrollView? view,
        int? perspectiveTrollId,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PublicGuildDiplomacyRelation>> GetPublicGuildDiplomacyAsync(
        int? perspectiveTrollId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<TrollDiplomacyEntry>> EnrichCustomDiplomacyAsync(
        IReadOnlyList<TrollDiplomacyRelation> relations,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetPublicGuildNamesAsync(CancellationToken cancellationToken);
}
