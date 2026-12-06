using System.Data;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using TrollIt.Application.Auth;
using TrollIt.Application.Auth.Ports;
using TrollIt.Domain.Auth;
using TrollIt.Domain.Profiles;

namespace TrollIt.Infrastructure.Auth;

public sealed class SqlUserRepository(IConfiguration configuration) : IUserRepository, IRestrictedPasswordStore
{
    private sealed record UserRow(
        Guid Id,
        string TrollNumber,
        string DisplayName,
        string PasswordHash,
        string RestrictedPasswordProtected,
        DateTime CreatedAt)
    {
        public UserAccount ToAccount() =>
            UserAccount.Restore(Id, TrollIt.Domain.Auth.TrollNumber.Parse(TrollNumber), DisplayName, PasswordHash, CreatedAt);
    }

    public async Task<string?> FindProtectedAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(
                "dbo.Users_GetRestrictedPasswordProtected",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task<UserAccount?> FindByTrollNumberAsync(
        TrollNumber trollNumber,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var row = await connection.QuerySingleOrDefaultAsync<UserRow>(
            new CommandDefinition(
                "dbo.Users_GetByNormalizedTrollNumber",
                new { NormalizedTrollNumber = trollNumber.Value },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        return row?.ToAccount();
    }

    public async Task CreateAsync(
        UserAccount user,
        TrollProfile profile,
        string restrictedPasswordProtected,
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
                        TrollNumber = user.TrollNumber.Value,
                        NormalizedTrollNumber = user.TrollNumber.Value,
                        user.DisplayName,
                        user.PasswordHash,
                        RestrictedPasswordProtected = restrictedPasswordProtected,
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

    public async Task<bool> UpdateAsync(
        UserAccount user,
        bool updateDisplayName,
        string? restrictedPasswordProtected,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        return await connection.QuerySingleAsync<bool>(
            new CommandDefinition(
                "dbo.Users_UpdatePassword",
                new
                {
                    UserId = user.Id,
                    user.PasswordHash,
                    RestrictedPasswordProtected = restrictedPasswordProtected,
                    DisplayName = updateDisplayName ? user.DisplayName : null
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
    }

    public async Task<ImportUserResult> ImportAsync(
        UserAccount user,
        string restrictedPasswordProtected,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        var row = await connection.QuerySingleAsync<ImportUserRow>(
            new CommandDefinition(
                "dbo.Users_ImportIfMissing",
                new
                {
                    user.Id,
                    TrollNumber = user.TrollNumber.Value,
                    user.DisplayName,
                    user.PasswordHash,
                    RestrictedPasswordProtected = restrictedPasswordProtected,
                    user.CreatedAt
                },
                commandType: CommandType.StoredProcedure,
                cancellationToken: cancellationToken));
        return new ImportUserResult(row.ToAccount(), row.Created);
    }

    private sealed record ImportUserRow(
        bool Created,
        Guid Id,
        string TrollNumber,
        string DisplayName,
        string PasswordHash,
        DateTime CreatedAt)
    {
        public UserAccount ToAccount() =>
            UserAccount.Restore(Id, TrollIt.Domain.Auth.TrollNumber.Parse(TrollNumber), DisplayName, PasswordHash, CreatedAt);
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
