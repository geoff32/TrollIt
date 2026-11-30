using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using TrollIt.Infrastructure.Mountyhall;

namespace TrollIt.WebApi.Mountyhall;

public sealed class PublicTrollDirectory(HttpClient httpClient, IMemoryCache memoryCache)
{
    private static readonly Uri TrollsSource = new("https://ftp.mountyhall.com/Public_Trolls3.json");
    private static readonly Uri GuildsSource = new("https://ftp.mountyhall.com/Public_Guildes.json");
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };
    private const string TrollsCacheKey = "mountyhall-public-trolls";
    private const string GuildsCacheKey = "mountyhall-public-guilds";

    public async Task<TrollView?> EnrichWithPublicTrollDetailsAsync(
        TrollView? view,
        CancellationToken cancellationToken)
    {
        if (view is null)
        {
            return view;
        }

        view = view with
        {
            Entities = view.Entities
                .Select(entity => IsMonster(entity)
                    ? entity with
                    {
                        Level = MonsterLevelCalculator.GetLevel(entity.Name) ?? entity.Level,
                        Family = MonsterLevelCalculator.GetFamily(entity.Name),
                        MonsterBaseName = MonsterLevelCalculator.GetBaseName(entity.Name)
                    }
                    : entity)
                .ToArray()
        };

        if (!view.Entities.Any(IsTroll))
        {
            return view;
        }

        var trolls = await memoryCache.GetOrCreateAsync(TrollsCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            using var response = await httpClient.GetAsync(
                TrollsSource,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<Dictionary<int, PublicTroll>>(
                stream,
                JsonOptions,
                cancellationToken)
                ?? throw new JsonException("The public troll directory returned an empty response.");
        });

        if (trolls is null)
        {
            throw new JsonException("The public troll directory could not be loaded.");
        }

        Dictionary<int, string?>? guilds = null;
        if (view.Entities.Any(entity =>
                IsTroll(entity) &&
                trolls.TryGetValue(entity.Id, out var troll) &&
                troll?.Guildes?.Any(guild =>
                    int.TryParse(guild.IDGuilde, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) == true))
        {
            guilds = await GetGuildsAsync(cancellationToken);
        }

        return view with
        {
            Entities = view.Entities
                .Select(entity =>
                {
                    if (!IsTroll(entity) ||
                        !trolls.TryGetValue(entity.Id, out var troll) ||
                        troll is null)
                    {
                        return entity;
                    }

                    var race = troll.Race?.Trim();
                    var guildNames = troll.Guildes?
                        .Select(guild =>
                            int.TryParse(guild.IDGuilde, NumberStyles.Integer, CultureInfo.InvariantCulture, out var guildId) &&
                            guilds is not null &&
                            guilds.TryGetValue(guildId, out var guildName)
                                ? guildName?.Trim()
                                : null)
                        .Where(title => !string.IsNullOrWhiteSpace(title))
                        .Distinct(StringComparer.OrdinalIgnoreCase);
                    return entity with
                    {
                        Name = string.IsNullOrWhiteSpace(entity.Name) ? troll.Nom : entity.Name,
                        Race = race,
                        ShortRaceName = string.IsNullOrEmpty(race) ? null : race[..1].ToUpperInvariant(),
                        Level = int.TryParse(troll.Niveau, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level)
                            ? level
                            : null,
                        GuildName = guildNames is null ? null : string.Join(", ", guildNames)
                    };
                })
                .ToArray()
        };
    }

    public async Task<IReadOnlyList<string>> GetPublicGuildNamesAsync(CancellationToken cancellationToken)
    {
        var guilds = await GetGuildsAsync(cancellationToken);
        return guilds.Values
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async Task<Dictionary<int, string?>> GetGuildsAsync(CancellationToken cancellationToken)
    {
        return await memoryCache.GetOrCreateAsync(GuildsCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            using var response = await httpClient.GetAsync(
                GuildsSource,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var directory = await JsonSerializer.DeserializeAsync<List<PublicGuildEntry>>(
                stream,
                JsonOptions,
                cancellationToken)
                ?? throw new JsonException("The public guild directory returned an empty response.");

            return directory
                .Where(guild => int.TryParse(guild.ID, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                .ToDictionary(
                    guild => int.Parse(guild.ID!, NumberStyles.Integer, CultureInfo.InvariantCulture),
                    guild => guild.Nom);
        }) ?? throw new JsonException("The public guild directory could not be loaded.");
    }

    private static bool IsTroll(TrollViewEntity entity) =>
        string.Equals(entity.Category, "troll", StringComparison.OrdinalIgnoreCase);

    private static bool IsMonster(TrollViewEntity entity) =>
        string.Equals(entity.Category, "monstre", StringComparison.OrdinalIgnoreCase);

    private sealed record PublicTroll(
        string? Nom,
        string? Race,
        string? Niveau,
        IReadOnlyList<PublicGuild>? Guildes);

    private sealed record PublicGuild(string? IDGuilde, string? Titre);

    private sealed record PublicGuildEntry(string? ID, string? Nom);
}
