namespace TrollIt.Infrastructure.Profiles;

public sealed record TrollProfile(
    int TrollId,
    string Name,
    string Race,
    string ShortRaceName,
    int Level,
    TrollSituation Situation,
    TrollCharacteristics Characteristics,
    IReadOnlyList<TrollTalent> Spells,
    IReadOnlyList<TrollTalent> Skills,
    IReadOnlyList<TrollBonusMalus> BonusMaluses,
    DateTime RetrievedAt);

public sealed record TrollSituation(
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
    string RetreatDirections);

public sealed record TrollCharacteristics(
    TrollCharacteristic Attack,
    TrollCharacteristic Dodge,
    TrollCharacteristic Damage,
    TrollCharacteristic Regeneration,
    TrollCharacteristic MaximumHealth,
    TrollCharacteristic CurrentHealth,
    TrollCharacteristic Sight,
    TrollCharacteristic MagicResistance,
    TrollCharacteristic MagicMastery,
    TrollCharacteristic Armor,
    TrollCharacteristic Delay,
    TrollCharacteristic Weight,
    TrollCharacteristic Concentration);

public sealed record TrollCharacteristic(double Value, double BonusMalus, double MagicalBonusMalus);

public sealed record TrollExhaustion(int Value, int BonusMalus);

public sealed record TrollTalent(int Id, string Name, IReadOnlyList<int> Levels, int Bonus);

public sealed record TrollBonusMalus(string Name, string Type, string Effect, string Duration);
