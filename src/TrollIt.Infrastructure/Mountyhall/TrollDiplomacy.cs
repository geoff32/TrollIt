namespace TrollIt.Infrastructure.Mountyhall;

public sealed record TrollDiplomacyRelation(
    string TargetType,
    int TargetId,
    string Relation);

public sealed record TrollDiplomacyEntry(
    string TargetType,
    int TargetId,
    string Relation,
    string? TargetName);

public sealed record PublicGuildDiplomacyRelation(
    int GuildId,
    string? GuildName,
    string TargetType,
    int TargetId,
    string? TargetName,
    string RelationName,
    int Level,
    string Relation);
