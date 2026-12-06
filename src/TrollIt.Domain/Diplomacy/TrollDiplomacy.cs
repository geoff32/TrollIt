namespace TrollIt.Domain.Diplomacy;

/// <summary>
/// Aggregate root for the custom diplomacy of a troll. Guarantees that every relation targets a valid id
/// and that a target appears at most once.
/// </summary>
public sealed class TrollDiplomacy
{
    private TrollDiplomacy(IReadOnlyList<TrollDiplomacyRelation> relations)
    {
        Relations = relations;
    }

    public IReadOnlyList<TrollDiplomacyRelation> Relations { get; }

    public static TrollDiplomacy Replace(IReadOnlyList<TrollDiplomacyRelation>? relations)
    {
        if (relations is null || relations.Any(relation =>
                relation is null || !DiplomacyRules.IsValidTargetId(relation.TargetId)))
        {
            throw new InvalidTrollDiplomacyRelationException();
        }

        if (DiplomacyRules.HasDuplicateTarget(relations, relation => (relation.TargetType, relation.TargetId)))
        {
            throw new DuplicateTrollDiplomacyTargetException();
        }

        return new TrollDiplomacy(relations.ToArray());
    }
}
