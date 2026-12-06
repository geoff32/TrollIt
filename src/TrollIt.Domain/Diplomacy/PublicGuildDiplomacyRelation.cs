namespace TrollIt.Domain.Diplomacy;

public sealed record PublicGuildDiplomacyRelation(
    int GuildId,
    string? GuildName,
    string TargetType,
    int TargetId,
    string? TargetName,
    string RelationName,
    int Level,
    string Relation);
