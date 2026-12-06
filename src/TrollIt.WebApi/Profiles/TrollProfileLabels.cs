using System.Globalization;
using System.Text;
using TrollIt.Domain.Profiles;

namespace TrollIt.WebApi.Profiles;

public static class TrollFlyEffects
{
    public static string Describe(string type) => NormalizeType(type) switch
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

public static class TrollEquipmentPositions
{
    public static string Name(int equipmentPosition) => equipmentPosition switch
    {
        1 => "Tête",
        2 => "Cou",
        4 => "Torse",
        8 => "Bras gauche",
        16 => "Bras droit",
        32 => "Pieds",
        64 => "Doigts",
        92 => "Ceinture",
        _ when equipmentPosition <= 0 => "Non porté",
        _ => $"Emplacement {equipmentPosition}"
    };
}
