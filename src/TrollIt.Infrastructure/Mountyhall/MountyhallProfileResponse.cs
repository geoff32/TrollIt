using System.Text.Json.Serialization;

namespace TrollIt.Infrastructure.Mountyhall;

internal sealed record MountyhallProfileResponse(
    [property: JsonPropertyName("Troll")] MountyhallTroll Troll,
    [property: JsonPropertyName("Situation")] MountyhallSituation Situation,
    [property: JsonPropertyName("Caracs")] MountyhallCharacteristics Characteristics,
    [property: JsonPropertyName("Sorts")] List<MountyhallTalent> Spells,
    [property: JsonPropertyName("Competences")] List<MountyhallTalent> Skills);

internal sealed record MountyhallTroll(
    [property: JsonPropertyName("Id")] int Id,
    [property: JsonPropertyName("Nom")] string Name,
    [property: JsonPropertyName("Race")] string Race,
    [property: JsonPropertyName("RaceNomCourt")] string ShortRaceName,
    [property: JsonPropertyName("Niveau")] int Level);

internal sealed record MountyhallSituation(
    [property: JsonPropertyName("X")] int X,
    [property: JsonPropertyName("Y")] int Y,
    [property: JsonPropertyName("N")] int N,
    [property: JsonPropertyName("Dla")] double Dla,
    [property: JsonPropertyName("Pa")] int ActionPoints,
    [property: JsonPropertyName("Fatigue")] MountyhallFatigue Fatigue,
    [property: JsonPropertyName("NbEsq")] int DodgeAttempts,
    [property: JsonPropertyName("Camouflage")] bool Camouflaged,
    [property: JsonPropertyName("Invisible")] bool Invisible,
    [property: JsonPropertyName("Intangible")] bool Intangible,
    [property: JsonPropertyName("NbCA")] int CounterAttackCount,
    [property: JsonPropertyName("NbParades")] int ParadeCount,
    [property: JsonPropertyName("nbTouche")] int Hits,
    [property: JsonPropertyName("Glue")] bool Glue,
    [property: JsonPropertyName("ATerre")] bool Underground,
    [property: JsonPropertyName("Course")] int Course,
    [property: JsonPropertyName("Levitation")] int Levitation,
    [property: JsonPropertyName("dirRetraites")] string? RetreatDirections);

internal sealed record MountyhallCharacteristics(
    [property: JsonPropertyName("Att")] MountyhallCharacteristic Attack,
    [property: JsonPropertyName("Esq")] MountyhallCharacteristic Dodge,
    [property: JsonPropertyName("Deg")] MountyhallCharacteristic Damage,
    [property: JsonPropertyName("Reg")] MountyhallCharacteristic Regeneration,
    [property: JsonPropertyName("PvMax")] MountyhallCharacteristic MaximumHealth,
    [property: JsonPropertyName("PvActuels")] MountyhallCharacteristic CurrentHealth,
    [property: JsonPropertyName("Vue")] MountyhallCharacteristic Sight,
    [property: JsonPropertyName("Rm")] MountyhallCharacteristic MagicResistance,
    [property: JsonPropertyName("Mm")] MountyhallCharacteristic MagicMastery,
    [property: JsonPropertyName("Arm")] MountyhallCharacteristic Armor,
    [property: JsonPropertyName("Dla")] MountyhallCharacteristic Delay,
    [property: JsonPropertyName("Poids")] MountyhallCharacteristic Weight,
    [property: JsonPropertyName("Concentration")] MountyhallCharacteristic Concentration);

internal sealed record MountyhallCharacteristic(
    [property: JsonPropertyName("Car")] double Value,
    [property: JsonPropertyName("Bmp")] double BonusMalus,
    [property: JsonPropertyName("Bmm")] double MagicalBonusMalus);

internal sealed record MountyhallFatigue(
    [property: JsonPropertyName("Car")] int Value,
    [property: JsonPropertyName("Bm")] int BonusMalus);

internal sealed record MountyhallTalent(
    [property: JsonPropertyName("Id")] int Id,
    [property: JsonPropertyName("Nom")] string Name,
    [property: JsonPropertyName("Niveaux")] List<int> Levels,
    [property: JsonPropertyName("Bonus")] int Bonus);
