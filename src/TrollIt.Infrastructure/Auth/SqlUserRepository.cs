using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using TrollIt.Infrastructure.Profiles;

namespace TrollIt.Infrastructure.Auth;

public sealed class SqlUserRepository(IConfiguration configuration) : IUserRepository
{
    public async Task<UserRecord?> FindByTrollNumberAsync(
        string normalizedTrollNumber,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserRecord>(
            new CommandDefinition(
                "dbo.Users_GetByNormalizedTrollNumber",
                new { NormalizedTrollNumber = normalizedTrollNumber },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task CreateAsync(
        UserRecord user,
        string normalizedTrollNumber,
        TrollProfile profile,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        try
        {
            await connection.ExecuteAsync(
                new CommandDefinition(
                    "dbo.Users_Create",
                    new
                    {
                        user.Id,
                        user.TrollNumber,
                        NormalizedTrollNumber = normalizedTrollNumber,
                        user.DisplayName,
                        user.PasswordHash,
                        user.RestrictedPasswordProtected,
                        user.CreatedAt,
                        ProfileCharacteristicsJson = SerializeCharacteristics(profile.Characteristics),
                        ProfileSpellsJson = SerializeTalents(profile.Spells),
                        ProfileSkillsJson = SerializeTalents(profile.Skills),
                        ProfileBonusMalusesJson = SerializeBonusMaluses(profile.BonusMaluses),
                        ProfileFliesJson = JsonSerializer.Serialize(profile.Flies, JsonSerializerOptions.Web),
                        ProfileFliesRetrieved = false,
                        ProfileTrollId = profile.TrollId,
                        ProfileName = profile.Name,
                        ProfileRace = profile.Race,
                        ProfileShortRaceName = profile.ShortRaceName,
                        ProfileLevel = profile.Level,
                        ProfileX = profile.Situation.X,
                        ProfileY = profile.Situation.Y,
                        ProfileN = profile.Situation.N,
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
                        ProfileRetreatDirections = profile.Situation.RetreatDirections
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new UserAlreadyExistsException(exception);
        }
    }

    public async Task<bool> UpdatePasswordAsync(
        Guid userId,
        string passwordHash,
        string restrictedPasswordProtected,
        string? displayName,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleAsync<bool>(
            new CommandDefinition(
                "dbo.Users_UpdatePassword",
                new
                {
                    UserId = userId,
                    PasswordHash = passwordHash,
                    RestrictedPasswordProtected = restrictedPasswordProtected,
                    DisplayName = displayName
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task<UserRecord> ImportAsync(UserRecord user, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleAsync<UserRecord>(
            new CommandDefinition(
                "dbo.Users_ImportIfMissing",
                new
                {
                    user.Id,
                    user.TrollNumber,
                    user.DisplayName,
                    user.PasswordHash,
                    user.RestrictedPasswordProtected,
                    user.CreatedAt
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("trollit")
            ?? throw new InvalidOperationException("The 'trollit' SQL Server connection string is not configured.");
        return new SqlConnection(connectionString);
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
        return JsonSerializer.Serialize(rows, JsonSerializerOptions.Web);
    }

    private static string SerializeTalents(IReadOnlyList<TrollTalent> talents) =>
        JsonSerializer.Serialize(talents, JsonSerializerOptions.Web);

    private static string SerializeBonusMaluses(IReadOnlyList<TrollBonusMalus> bonusMaluses) =>
        JsonSerializer.Serialize(bonusMaluses, JsonSerializerOptions.Web);

    private static object ToRow(string name, TrollCharacteristic characteristic) => new
    {
        Name = name,
        characteristic.Value,
        characteristic.BonusMalus,
        characteristic.MagicalBonusMalus
    };
}
