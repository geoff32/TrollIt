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
    IReadOnlyList<TrollEquipment> Equipment,
    DateTime? EquipmentRetrievedAt,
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
    TrollCharacteristic Concentration)
{
    public double InjuryPenaltyMinutes
    {
        get
        {
            var maximumHealthTotal =
                MaximumHealth.Value + MaximumHealth.BonusMalus + MaximumHealth.MagicalBonusMalus;
            if (!double.IsFinite(maximumHealthTotal) || maximumHealthTotal <= 0)
            {
                return 0;
            }

            var currentHealthTotal =
                CurrentHealth.Value + CurrentHealth.BonusMalus + CurrentHealth.MagicalBonusMalus;
            return Math.Max(0, maximumHealthTotal - currentHealthTotal) * 250 / maximumHealthTotal;
        }
    }
}

public sealed record TrollCharacteristic(double Value, double BonusMalus, double MagicalBonusMalus);

public sealed record TrollExhaustion(int Value, int BonusMalus);

public sealed record TrollTalent(int Id, string Name, IReadOnlyList<int> Levels, int Bonus);

public sealed record TrollBonusMalus(string Name, string Type, string Effect, string Duration);

public sealed record TrollEquipment(
    string Id,
    int EquipmentPosition,
    string Type,
    bool IsIdentified,
    string Name,
    string Magic,
    string Description,
    string Weight,
    string Solidity)
{
    public string EquipmentPositionName => EquipmentPosition switch
    {
        1 => "Tête",
        2 => "Cou",
        4 => "Torse",
        8 => "Bras gauche",
        16 => "Bras droit",
        32 => "Pieds",
        64 => "Doigts",
        92 => "Ceinture",
        _ when EquipmentPosition <= 0 => "Non porté",
        _ => $"Emplacement {EquipmentPosition}"
    };
}
