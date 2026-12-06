using TrollIt.Domain.Profiles;

namespace TrollIt.WebApi.Profiles;

public sealed record TrollProfileResponse(
    int TrollId,
    string Name,
    string Race,
    string ShortRaceName,
    int Level,
    TrollSituationResponse Situation,
    TrollCharacteristics Characteristics,
    IReadOnlyList<TrollTalent> Spells,
    IReadOnlyList<TrollTalent> Skills,
    IReadOnlyList<TrollFlyResponse> Flies,
    DateTime? FliesRetrievedAt,
    IReadOnlyList<TrollBonusMalus> BonusMaluses,
    IReadOnlyList<TrollEquipmentResponse> Equipment,
    DateTime? EquipmentRetrievedAt,
    DateTime RetrievedAt)
{
    public static TrollProfileResponse From(TrollProfile profile) =>
        new(
            profile.TrollId,
            profile.Name,
            profile.Race,
            profile.ShortRaceName,
            profile.Level,
            TrollSituationResponse.From(profile.Situation),
            profile.Characteristics,
            profile.Spells,
            profile.Skills,
            profile.Flies.Select(TrollFlyResponse.From).ToArray(),
            profile.FliesRetrievedAt,
            profile.BonusMaluses,
            profile.Equipment.Select(TrollEquipmentResponse.From).ToArray(),
            profile.EquipmentRetrievedAt,
            profile.RetrievedAt);
}

public sealed record TrollSituationResponse(
    int X,
    int Y,
    int N,
    double Dla,
    int ActionPoints,
    TrollExhaustion Exhaustion,
    int DodgeAttempts,
    bool Camouflaged,
    bool Invisible,
    bool Intangible,
    int CounterAttackCount,
    int ParadeCount,
    int Hits,
    bool Glue,
    bool Underground,
    int Course,
    int Levitation,
    string RetreatDirections)
{
    public static TrollSituationResponse From(TrollSituation situation) =>
        new(
            situation.Position.X,
            situation.Position.Y,
            situation.Position.N,
            situation.Dla,
            situation.ActionPoints,
            situation.Exhaustion,
            situation.DodgeAttempts,
            situation.Camouflaged,
            situation.Invisible,
            situation.Intangible,
            situation.CounterAttackCount,
            situation.ParadeCount,
            situation.Hits,
            situation.Glue,
            situation.Underground,
            situation.Course,
            situation.Levitation,
            situation.RetreatDirections);
}

public sealed record TrollFlyResponse(string Id, string Name, string Type, string Age, string Presence, string Effect)
{
    public static TrollFlyResponse From(TrollFly fly) =>
        new(fly.Id, fly.Name, fly.Type, fly.Age, fly.Presence, TrollFlyEffects.Describe(fly.Type));
}

public sealed record TrollEquipmentResponse(
    string Id,
    int EquipmentPosition,
    string Type,
    bool IsIdentified,
    string Name,
    string Magic,
    string Description,
    string Weight,
    string Solidity,
    string EquipmentPositionName)
{
    public static TrollEquipmentResponse From(TrollEquipment equipment) =>
        new(
            equipment.Id,
            equipment.EquipmentPosition,
            equipment.Type,
            equipment.IsIdentified,
            equipment.Name,
            equipment.Magic,
            equipment.Description,
            equipment.Weight,
            equipment.Solidity,
            TrollEquipmentPositions.Name(equipment.EquipmentPosition));
}

public sealed record PositionResponse(int X, int Y, int N);
