using TrollIt.Domain.Profiles;
using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace TrollIt.Infrastructure.Profiles;

public sealed class SqlTrollProfileRepository(IConfiguration configuration) : ITrollProfileRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<TrollProfile?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        using var results = await connection.QueryMultipleAsync(new CommandDefinition(
                "dbo.TrollProfiles_GetByUserId",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));

        var profiles = (await results.ReadAsync<TrollProfileRow>()).AsList();
        if (profiles.Count == 0)
        {
            return null;
        }

        var characteristics = (await results.ReadAsync<TrollProfileCharacteristicRow>()).AsList();
        var talents = (await results.ReadAsync<TrollProfileTalentRow>()).AsList();
        var talentLevels = (await results.ReadAsync<TrollProfileTalentLevelRow>()).AsList();
        var bonusMaluses = (await results.ReadAsync<TrollProfileBonusMalusRow>()).AsList();
        var equipmentSnapshots = (await results.ReadAsync<TrollProfileEquipmentSnapshotRow>()).AsList();
        var equipment = (await results.ReadAsync<TrollProfileEquipmentRow>()).AsList();
        var flies = (await results.ReadAsync<TrollProfileFlyRow>()).AsList();
        var fliesSnapshots = (await results.ReadAsync<TrollProfileFlySnapshotRow>()).AsList();
        return TrollProfileAssembler.Assemble(new TrollProfileRows(
            profiles[0], characteristics, talents, talentLevels, bonusMaluses,
            new TrollProfileEquipmentRows(equipmentSnapshots, equipment),
            new TrollProfileFlyRows(flies, fliesSnapshots)));
    }

    public async Task SaveAsync(Guid userId, TrollProfile profile, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollProfiles_Refresh",
            new
            {
                UserId = userId,
                ProfileTrollId = profile.TrollId,
                ProfileName = profile.Name,
                ProfileRace = profile.Race,
                ProfileShortRaceName = profile.ShortRaceName,
                ProfileLevel = profile.Level,
                ProfileX = profile.Situation.Position.X,
                ProfileY = profile.Situation.Position.Y,
                ProfileN = profile.Situation.Position.N,
                ProfileDla = profile.Situation.Dla,
                ProfileActionPoints = profile.Situation.ActionPoints,
                ExhaustionValue = profile.Situation.Exhaustion.Value,
                ExhaustionBonusMalus = profile.Situation.Exhaustion.BonusMalus,
                ProfileDodgeAttempts = profile.Situation.DodgeAttempts,
                ProfileCamouflaged = profile.Situation.Camouflaged,
                ProfileInvisible = profile.Situation.Invisible,
                ProfileIntangible = profile.Situation.Intangible,
                ProfileCounterAttackCount = profile.Situation.CounterAttackCount,
                ProfileParadeCount = profile.Situation.ParadeCount,
                ProfileHits = profile.Situation.Hits,
                ProfileGlue = profile.Situation.Glue,
                ProfileUnderground = profile.Situation.Underground,
                ProfileCourse = profile.Situation.Course,
                ProfileLevitation = profile.Situation.Levitation,
                ProfileRetreatDirections = profile.Situation.RetreatDirections,
                ProfileCharacteristicsJson = SerializeCharacteristics(profile.Characteristics),
                ProfileSpellsJson = JsonSerializer.Serialize(profile.Spells, JsonOptions),
                ProfileSkillsJson = JsonSerializer.Serialize(profile.Skills, JsonOptions)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task SaveBonusMalusesAsync(
        Guid userId,
        IReadOnlyList<TrollBonusMalus> bonusMaluses,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollProfileBonusMaluses_Refresh",
            new
            {
                UserId = userId,
                BonusMalusesJson = JsonSerializer.Serialize(bonusMaluses, JsonOptions)
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task SaveFliesAsync(
        Guid userId,
        IReadOnlyList<TrollFly> flies,
        DateTime retrievedAt,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollProfileFlies_Refresh",
            new
            {
                UserId = userId,
                FliesJson = JsonSerializer.Serialize(flies, JsonOptions),
                RetrievedAt = retrievedAt
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task SaveEquipmentAsync(
        Guid userId,
        IReadOnlyList<TrollEquipment> equipment,
        DateTime retrievedAt,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.TrollProfileEquipment_Refresh",
            new
            {
                UserId = userId,
                EquipmentPayload = JsonSerializer.Serialize(equipment, JsonOptions),
                RetrievedAt = retrievedAt
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    private static string SerializeCharacteristics(TrollCharacteristics characteristics)
    {
        var rows = new[]
        {
            ToRow("Attack", characteristics.Attack),
            ToRow("Dodge", characteristics.Dodge),
            ToRow("Damage", characteristics.Damage),
            ToRow("Regeneration", characteristics.Regeneration),
            ToRow("MaximumHealth", characteristics.MaximumHealth),
            ToRow("CurrentHealth", characteristics.CurrentHealth),
            ToRow("Sight", characteristics.Sight),
            ToRow("MagicResistance", characteristics.MagicResistance),
            ToRow("MagicMastery", characteristics.MagicMastery),
            ToRow("Armor", characteristics.Armor),
            ToRow("Delay", characteristics.Delay),
            ToRow("Weight", characteristics.Weight),
            ToRow("Concentration", characteristics.Concentration)
        };
        return JsonSerializer.Serialize(rows, JsonOptions);
    }

    private static object ToRow(string name, TrollCharacteristic characteristic) => new
    {
        Name = name,
        characteristic.Value,
        characteristic.BonusMalus,
        characteristic.MagicalBonusMalus
    };

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
    }
}
