using System.Globalization;
using System.Net;
using System.Text.Json;
using TrollIt.Infrastructure.Profiles;

namespace TrollIt.Infrastructure.Mountyhall;

internal sealed class MountyhallProfileService(
    HttpClient httpClient,
    ITrollScriptCallCounter scriptCallCounter) : ITrollProfileService
{
    private const string ProfileScriptName = "SP_Profil4.php";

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
        if (content.TrimStart().StartsWith("Erreur", StringComparison.OrdinalIgnoreCase))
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

    private static TrollProfile MapProfile(MountyhallProfileResponse profile) =>
        new(
            profile.Troll.Id,
            profile.Troll.Name,
            profile.Troll.Race,
            profile.Troll.ShortRaceName,
            profile.Troll.Level,
            new TrollSituation(
                profile.Situation.X,
                profile.Situation.Y,
                profile.Situation.N,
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
            DateTime.UtcNow);

    private static TrollCharacteristic MapCharacteristic(MountyhallCharacteristic characteristic) =>
        new(characteristic.Value, characteristic.BonusMalus, characteristic.MagicalBonusMalus);

    private static TrollTalent MapTalent(MountyhallTalent talent) =>
        new(talent.Id, talent.Name, talent.Levels, talent.Bonus);
}
