using TrollIt.Domain.Map;
using TrollIt.Domain.Profiles;
using System.Globalization;
using System.Net;
using System.Text.Json;
using TrollIt.Application.ScriptCalls.Ports;
using TrollIt.Domain.Views;

namespace TrollIt.Infrastructure.Profiles;

internal sealed class MountyhallProfileService(
    HttpClient httpClient,
    ITrollScriptCallCounter scriptCallCounter) : ITrollProfileService
{
    private const string ProfileScriptName = "SP_Profil4.php";
    private const string BonusMalusScriptName = "SP_Bonusmalus.php";
    private const string FlyScriptName = "SP_Mouche.php";
    private const string EquipmentScriptName = "SP_Equipement.php";
    private const string ErrorResponsePrefix = "Erreur";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<TrollProfile> GetProfileAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.IncrementAsync(trollNumber, ProfileScriptName, cancellationToken);
        var uri = $"{ProfileScriptName}?Numero={Uri.EscapeDataString(trollNumber)}" +
                  $"&Motdepasse={Uri.EscapeDataString(restrictedPassword)}";
        using var response = await httpClient.GetAsync(
            uri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidTrollCredentialsException();
        }

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (content.TrimStart().StartsWith(ErrorResponsePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidTrollCredentialsException();
        }

        var mountyhallProfile = JsonSerializer.Deserialize<MountyhallProfileResponse>(content, JsonOptions)
            ?? throw new JsonException("The profile script returned an empty response.");

        if (!string.Equals(
                mountyhallProfile.Troll.Id.ToString(CultureInfo.InvariantCulture),
                trollNumber,
                StringComparison.Ordinal))
        {
            throw new InvalidTrollCredentialsException();
        }

        return MapProfile(mountyhallProfile);
    }

    public async Task<IReadOnlyList<TrollBonusMalus>> GetBonusMalusesAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.IncrementAsync(trollNumber, BonusMalusScriptName, cancellationToken);
        var uri = $"{BonusMalusScriptName}?Numero={Uri.EscapeDataString(trollNumber)}" +
                  $"&Motdepasse={Uri.EscapeDataString(restrictedPassword)}";
        using var response = await httpClient.GetAsync(
            uri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidTrollCredentialsException();
        }

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (content.TrimStart().StartsWith(ErrorResponsePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidTrollCredentialsException();
        }

        return content
            .TrimStart('\uFEFF')
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseBonusMalus)
            .ToArray();
    }

    public async Task<IReadOnlyList<TrollEquipment>> GetEquipmentAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.IncrementAsync(trollNumber, EquipmentScriptName, cancellationToken);
        var uri = $"{EquipmentScriptName}?Numero={Uri.EscapeDataString(trollNumber)}" +
                  $"&Motdepasse={Uri.EscapeDataString(restrictedPassword)}&withSolidite=1";
        using var response = await httpClient.GetAsync(
            uri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidTrollCredentialsException();
        }

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (content.TrimStart().StartsWith(ErrorResponsePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidTrollCredentialsException();
        }

        return content
            .TrimStart('\uFEFF')
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseEquipment)
            .ToArray();
    }

    public async Task<IReadOnlyList<TrollFly>> GetFliesAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.IncrementAsync(trollNumber, FlyScriptName, cancellationToken);
        var uri = $"{FlyScriptName}?Numero={Uri.EscapeDataString(trollNumber)}" +
                  $"&Motdepasse={Uri.EscapeDataString(restrictedPassword)}";
        using var response = await httpClient.GetAsync(
            uri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new InvalidTrollCredentialsException();
        }

        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (content.TrimStart().StartsWith(ErrorResponsePrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidTrollCredentialsException();
        }

        return content
            .TrimStart('\uFEFF')
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(ParseFly)
            .ToArray();
    }

    private static TrollBonusMalus ParseBonusMalus(string line)
    {
        var fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (fields.Length != 4)
        {
            throw new JsonException("The bonus/malus script returned a row with an unexpected format.");
        }

        return new TrollBonusMalus(fields[0], fields[1], fields[2], fields[3]);
    }

    private static TrollEquipment ParseEquipment(string line)
    {
        var fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (fields.Length != 9)
        {
            throw new FormatException("The equipment script returned a row with an unexpected format.");
        }

        return new TrollEquipment(
            fields[0],
            ParseEquipmentPosition(fields[1]),
            fields[2],
            ParseEquipmentBoolean(fields[3]),
            fields[4],
            fields[5],
            fields[6],
            fields[7],
            fields[8]);
    }

    private static TrollFly ParseFly(string line)
    {
        var fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (fields.Length != 5)
        {
            throw new FormatException("The fly script returned a row with an unexpected format.");
        }

        return new TrollFly(fields[0], fields[1], fields[2], fields[3], fields[4]);
    }

    private static int ParseEquipmentPosition(string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var position))
        {
            throw new FormatException("The equipment script returned an invalid equipment position.");
        }

        return position;
    }

    private static bool ParseEquipmentBoolean(string value) =>
        value.ToLowerInvariant() switch
        {
            "1" or "oui" or "true" or "o" => true,
            "0" or "non" or "false" or "n" => false,
            _ => throw new FormatException("The equipment script returned an invalid boolean field.")
        };

    private static TrollProfile MapProfile(MountyhallProfileResponse profile) =>
        new(
            profile.Troll.Id,
            profile.Troll.Name,
            profile.Troll.Race,
            profile.Troll.ShortRaceName,
            profile.Troll.Level,
            new TrollSituation(
                new MapPosition(profile.Situation.X, profile.Situation.Y, profile.Situation.N),
                profile.Situation.Dla,
                profile.Situation.ActionPoints,
                new TrollExhaustion(profile.Situation.Fatigue.Value, profile.Situation.Fatigue.BonusMalus),
                profile.Situation.DodgeAttempts,
                profile.Situation.Camouflaged,
                profile.Situation.Invisible,
                profile.Situation.Intangible,
                profile.Situation.CounterAttackCount,
                profile.Situation.ParadeCount,
                profile.Situation.Hits,
                profile.Situation.Glue,
                profile.Situation.Underground,
                profile.Situation.Course,
                profile.Situation.Levitation,
                profile.Situation.RetreatDirections ?? string.Empty),
            new TrollCharacteristics(
                MapCharacteristic(profile.Characteristics.Attack),
                MapCharacteristic(profile.Characteristics.Dodge),
                MapCharacteristic(profile.Characteristics.Damage),
                MapCharacteristic(profile.Characteristics.Regeneration),
                MapCharacteristic(profile.Characteristics.MaximumHealth),
                MapCharacteristic(profile.Characteristics.CurrentHealth),
                MapCharacteristic(profile.Characteristics.Sight),
                MapCharacteristic(profile.Characteristics.MagicResistance),
                MapCharacteristic(profile.Characteristics.MagicMastery),
                MapCharacteristic(profile.Characteristics.Armor),
                MapCharacteristic(profile.Characteristics.Delay),
                MapCharacteristic(profile.Characteristics.Weight),
                MapCharacteristic(profile.Characteristics.Concentration)),
            profile.Spells.Select(MapTalent).ToArray(),
            profile.Skills.Select(MapTalent).ToArray(),
            Array.Empty<TrollFly>(),
            null,
            Array.Empty<TrollBonusMalus>(),
            Array.Empty<TrollEquipment>(),
            null,
            DateTime.UtcNow);

    private static TrollCharacteristic MapCharacteristic(MountyhallCharacteristic characteristic) =>
        new(characteristic.Value, characteristic.BonusMalus, characteristic.MagicalBonusMalus);

    private static TrollTalent MapTalent(MountyhallTalent talent) =>
        new(talent.Id, talent.Name, talent.Levels, talent.Bonus);
}
