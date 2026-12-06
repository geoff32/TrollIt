using TrollIt.Domain.Diplomacy;
using TrollIt.Domain.Groups;

namespace TrollIt.Infrastructure.Storage;

public static class DiplomacyStorageCodes
{
    public static string ToCode(this DiplomacyTargetType targetType) => targetType switch
    {
        DiplomacyTargetType.Troll => "T",
        DiplomacyTargetType.Guild => "G",
        _ => throw new ArgumentOutOfRangeException(nameof(targetType))
    };

    public static string ToCode(this DiplomacyRelationKind relation) => relation switch
    {
        DiplomacyRelationKind.Ally => "ally",
        DiplomacyRelationKind.Enemy => "enemy",
        _ => throw new ArgumentOutOfRangeException(nameof(relation))
    };

    public static DiplomacyTargetType ParseTargetType(string code) => code switch
    {
        "T" => DiplomacyTargetType.Troll,
        "G" => DiplomacyTargetType.Guild,
        _ => throw new FormatException($"Unknown diplomacy target type '{code}'.")
    };

    public static DiplomacyRelationKind ParseRelation(string code) => code switch
    {
        "ally" => DiplomacyRelationKind.Ally,
        "enemy" => DiplomacyRelationKind.Enemy,
        _ => throw new FormatException($"Unknown diplomacy relation '{code}'.")
    };
}

public static class TrollGroupRoleStorageCodes
{
    public static string ToStorageValue(this TrollGroupRole role) => role switch
    {
        TrollGroupRole.Member => "member",
        TrollGroupRole.Administrator => "administrator",
        TrollGroupRole.Owner => "owner",
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    public static TrollGroupRole Parse(string value) => value switch
    {
        "member" => TrollGroupRole.Member,
        "administrator" => TrollGroupRole.Administrator,
        "owner" => TrollGroupRole.Owner,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };
}

public static class HuntingGroupTypeStorageCodes
{
    public static string ToStorageValue(this HuntingGroupType type) => type switch
    {
        HuntingGroupType.Private => "private",
        HuntingGroupType.Shared => "shared",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static HuntingGroupType Parse(string value) => value switch
    {
        "private" => HuntingGroupType.Private,
        "shared" => HuntingGroupType.Shared,
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, null)
    };
}
