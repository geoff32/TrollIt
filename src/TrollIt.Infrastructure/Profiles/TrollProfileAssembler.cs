using TrollIt.Domain.Map;
using TrollIt.Domain.Profiles;
namespace TrollIt.Infrastructure.Profiles;

internal sealed record TrollProfileRow(
    Guid UserId,
    int TrollId,
    string Name,
    string Race,
    string ShortRaceName,
    int Level,
    int X,
    int Y,
    int N,
    double Dla,
    int ActionPoints,
    int ExhaustionValue,
    int ExhaustionBonusMalus,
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
    string RetreatDirections,
    DateTime RetrievedAt);

internal sealed record TrollProfileCharacteristicRow(
    Guid UserId,
    string Name,
    double Value,
    double BonusMalus,
    double MagicalBonusMalus);

internal sealed record TrollProfileTalentRow(
    Guid UserId,
    string Category,
    int TalentOrdinal,
    int Id,
    string Name,
    int Bonus);

internal sealed record TrollProfileTalentLevelRow(
    Guid UserId,
    string Category,
    int TalentOrdinal,
    int LevelOrdinal,
    int Level);

internal sealed record TrollProfileBonusMalusRow(
    Guid UserId,
    int BonusMalusOrdinal,
    string Name,
    string Type,
    string Effect,
    string Duration);

internal sealed record TrollProfileEquipmentSnapshotRow(Guid UserId, DateTime RetrievedAt);

internal sealed record TrollProfileEquipmentRow(
    Guid UserId,
    int EquipmentOrdinal,
    string Id,
    int EquipmentPosition,
    string Type,
    bool IsIdentified,
    string Name,
    string Magic,
    string Description,
    string Weight,
    string Solidity);

internal sealed record TrollProfileFlyRow(
    Guid UserId,
    int FlyOrdinal,
    string Id,
    string Name,
    string Type,
    string Age,
    string Presence);

internal sealed record TrollProfileFlySnapshotRow(Guid UserId, DateTime RetrievedAt);

internal sealed record TrollProfileEquipmentRows(
    IEnumerable<TrollProfileEquipmentSnapshotRow> Snapshots,
    IEnumerable<TrollProfileEquipmentRow> Items);

internal sealed record TrollProfileFlyRows(
    IEnumerable<TrollProfileFlyRow> Items,
    IEnumerable<TrollProfileFlySnapshotRow> Snapshots);

internal sealed record TrollProfileRows(
    TrollProfileRow Profile,
    IEnumerable<TrollProfileCharacteristicRow> Characteristics,
    IEnumerable<TrollProfileTalentRow> Talents,
    IEnumerable<TrollProfileTalentLevelRow> TalentLevels,
    IEnumerable<TrollProfileBonusMalusRow> BonusMaluses,
    TrollProfileEquipmentRows Equipment,
    TrollProfileFlyRows Flies);

internal static class TrollProfileAssembler
{
    private static readonly string[] CharacteristicNames =
    [
        "Attack", "Dodge", "Damage", "Regeneration", "MaximumHealth", "CurrentHealth",
        "Sight", "MagicResistance", "MagicMastery", "Armor", "Delay", "Weight", "Concentration"
    ];

    public static TrollProfile Assemble(TrollProfileRows rows)
    {
        var (profile, characteristicRows, talentRows, levelRows, bonusMalusRows, equipmentRows, flyRows) = rows;
        var equipmentSnapshotRows = equipmentRows.Snapshots;
        var equipmentItemRows = equipmentRows.Items;
        var flyItemRows = flyRows.Items;
        var flySnapshotRows = flyRows.Snapshots;
        var characteristics = characteristicRows.ToDictionary(row => row.Name, StringComparer.OrdinalIgnoreCase);
        TrollCharacteristic GetCharacteristic(string name)
        {
            if (!characteristics.TryGetValue(name, out var value))
            {
                throw new InvalidOperationException($"The stored troll profile is missing the '{name}' characteristic.");
            }

            return new TrollCharacteristic(value.Value, value.BonusMalus, value.MagicalBonusMalus);
        }

        var levels = levelRows
            .GroupBy(row => (row.Category, row.TalentOrdinal), StringTupleComparer.Instance)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<int>)group.OrderBy(row => row.LevelOrdinal).Select(row => row.Level).ToArray(),
                StringTupleComparer.Instance);

        IReadOnlyList<TrollTalent> GetTalents(string category) =>
            talentRows
                .Where(row => string.Equals(row.Category, category, StringComparison.OrdinalIgnoreCase))
                .OrderBy(row => row.TalentOrdinal)
                .Select(row => new TrollTalent(
                    row.Id,
                    row.Name,
                    levels.GetValueOrDefault((row.Category, row.TalentOrdinal)) ?? Array.Empty<int>(),
                    row.Bonus))
                .ToArray();

        var equipmentSnapshot = equipmentSnapshotRows.FirstOrDefault();
        var equipmentItems = equipmentItemRows
            .OrderBy(row => row.EquipmentOrdinal)
            .Select(row => new TrollEquipment(
                row.Id,
                row.EquipmentPosition,
                row.Type,
                row.IsIdentified,
                row.Name,
                row.Magic,
                row.Description,
                row.Weight,
                row.Solidity))
            .ToArray();
        var flies = flyItemRows
            .OrderBy(row => row.FlyOrdinal)
            .Select(row => new TrollFly(row.Id, row.Name, row.Type, row.Age, row.Presence))
            .ToArray();
        var fliesSnapshot = flySnapshotRows.FirstOrDefault();

        return new TrollProfile(
            profile.TrollId,
            profile.Name,
            profile.Race,
            profile.ShortRaceName,
            profile.Level,
            new TrollSituation(
                new MapPosition(profile.X, profile.Y, profile.N),
                profile.Dla,
                profile.ActionPoints,
                new TrollExhaustion(profile.ExhaustionValue, profile.ExhaustionBonusMalus),
                profile.DodgeAttempts,
                profile.Camouflaged,
                profile.Invisible,
                profile.Intangible,
                profile.CounterAttackCount,
                profile.ParadeCount,
                profile.Hits,
                profile.Glue,
                profile.Underground,
                profile.Course,
                profile.Levitation,
                profile.RetreatDirections),
            new TrollCharacteristics(
                GetCharacteristic(CharacteristicNames[0]),
                GetCharacteristic(CharacteristicNames[1]),
                GetCharacteristic(CharacteristicNames[2]),
                GetCharacteristic(CharacteristicNames[3]),
                GetCharacteristic(CharacteristicNames[4]),
                GetCharacteristic(CharacteristicNames[5]),
                GetCharacteristic(CharacteristicNames[6]),
                GetCharacteristic(CharacteristicNames[7]),
                GetCharacteristic(CharacteristicNames[8]),
                GetCharacteristic(CharacteristicNames[9]),
                GetCharacteristic(CharacteristicNames[10]),
                GetCharacteristic(CharacteristicNames[11]),
                GetCharacteristic(CharacteristicNames[12])),
            GetTalents("spell"),
            GetTalents("skill"),
            flies,
            fliesSnapshot?.RetrievedAt,
            bonusMalusRows
                .OrderBy(row => row.BonusMalusOrdinal)
                .Select(row => new TrollBonusMalus(row.Name, row.Type, row.Effect, row.Duration))
                .ToArray(),
            equipmentItems,
            equipmentSnapshot?.RetrievedAt,
            profile.RetrievedAt);
    }

    private sealed class StringTupleComparer : IEqualityComparer<(string Category, int TalentOrdinal)>
    {
        public static StringTupleComparer Instance { get; } = new();

        public bool Equals((string Category, int TalentOrdinal) x, (string Category, int TalentOrdinal) y) =>
            x.TalentOrdinal == y.TalentOrdinal &&
            string.Equals(x.Category, y.Category, StringComparison.OrdinalIgnoreCase);

        public int GetHashCode((string Category, int TalentOrdinal) value) =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(value.Category), value.TalentOrdinal);
    }
}
