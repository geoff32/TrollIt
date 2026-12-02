using System.Globalization;
using System.Text;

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
    IReadOnlyList<TrollFly> Flies,
    DateTime? FliesRetrievedAt,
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

public sealed record TrollFly(string Id, string Name, string Type, string Age, string Presence)
{
    public string Effect => NormalizeType(Type) switch
    {
        "CROBATE" => "Attaque : +1",
        "LUNETTES" => "Vue : +1",
        "MIEL" => "Régénération : +1",
        "NABOLISANT" => "Dégâts : +1",
        "RIVATANT" => "Durée du tour : -20 minutes",
        "TELAITE" => "Points de vie : +5",
        "VERTIE" => "Esquive : +1",
        "XIDANT" => "Armure : +1",
        "HEROS" => "Aucun bonus (récompense de mission)",
        "CARNATION" => "Aucun bonus (réincarnation ou filiation)",
        "POGEE" => "Bonus de 3 mouches (au niveau 60, bonus variables selon le troll)",
        "TENTIVE" => "Concentration : +1 % (récompense de quête)",
        "NIVERSAIRE" => "RM : +5 % | MM : +5 %",
        "NHOYEL" => "Bonus pendant la période de Noël",
        _ => "Effet inconnu"
    };

    private static string NormalizeType(string type)
    {
        var trimmedType = type.Trim();
        if (trimmedType.StartsWith("à ", StringComparison.OrdinalIgnoreCase) ||
            trimmedType.StartsWith("a ", StringComparison.OrdinalIgnoreCase))
        {
            trimmedType = trimmedType[2..].Trim();
        }

        var decomposedType = trimmedType.Normalize(NormalizationForm.FormD);
        return string.Concat(decomposedType
                .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
            .Replace("'", string.Empty, StringComparison.Ordinal)
            .Replace("’", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
    }
}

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
