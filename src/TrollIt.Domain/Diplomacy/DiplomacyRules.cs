namespace TrollIt.Domain.Diplomacy;

public enum DiplomacyTargetType
{
    Troll,
    Guild
}

public enum DiplomacyRelationKind
{
    Ally,
    Enemy
}

public static class DiplomacyRules
{
    public static bool IsValidTargetId(int targetId) => targetId > 0;

    public static bool HasDuplicateTarget<T>(IEnumerable<T> relations, Func<T, (DiplomacyTargetType TargetType, int TargetId)> target) =>
        relations
            .GroupBy(target)
            .Any(group => group.Count() > 1);
}
