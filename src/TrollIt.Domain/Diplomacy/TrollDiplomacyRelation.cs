namespace TrollIt.Domain.Diplomacy;

public sealed record TrollDiplomacyRelation(
    DiplomacyTargetType TargetType,
    int TargetId,
    DiplomacyRelationKind Relation);

public sealed record TrollDiplomacyEntry(
    string TargetType,
    int TargetId,
    string Relation,
    string? TargetName);
