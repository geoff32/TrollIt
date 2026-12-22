using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Monsters;
using TrollIt.Domain.Diplomacy;
using TrollIt.Domain.Views;
using TrollIt.Infrastructure.Storage;

namespace TrollIt.Infrastructure.Views;

public sealed class PublicTrollDirectory(HttpClient httpClient, IMemoryCache memoryCache) : IPublicTrollDirectory
{
    private static readonly Uri TrollsSource = new("Public_Trolls3.json", UriKind.Relative);
    private static readonly Uri GuildsSource = new("Public_Guildes.json", UriKind.Relative);
    private static readonly Uri DiplomacySource = new("Public_Diplomatie.json", UriKind.Relative);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };
    private const string TrollsCacheKey = "mountyhall-public-trolls";
    private static readonly Dictionary<string, string> ShortRaceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Kastar"] = "K",
        ["Skrim"] = "S",
        ["Durakuir"] = "D",
        ["Tomawak"] = "T",
        ["Nkrwapu"] = "N",
        ["Kauriass"] = "A",
        ["Kroneck"] = "O",
        ["Skivark"] = "V",
    };
    private const string GuildsCacheKey = "mountyhall-public-guilds";
    private const string DiplomacyCacheKey = "mountyhall-public-diplomacy";

    public async Task<TrollView?> EnrichWithPublicTrollDetailsAsync(
        TrollView? view,
        int? perspectiveTrollId,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations,
        CancellationToken cancellationToken)
    {
        if (view is null)
        {
            return view;
        }

        view = view with
        {
            Entities = view.Entities
                .Select(EnrichMonster)
                .ToArray()
        };

        if (!view.Entities.Any(IsTroll))
        {
            return view;
        }

        var trolls = await GetTrollsAsync(cancellationToken);
        var perspectiveGuildIds = GetPerspectiveGuildIds(perspectiveTrollId, trolls);
        var diplomacy = perspectiveGuildIds.Count == 0
            ? null
            : CreateDiplomacyRelations(perspectiveGuildIds, await GetDiplomacyAsync(cancellationToken));

        Dictionary<int, string?>? guilds = null;
        if (view.Entities.Any(entity => IsTroll(entity) && HasNumericGuildMembership(entity.Id, trolls)))
        {
            guilds = await GetGuildsAsync(cancellationToken);
        }

        return view with
        {
            Entities = view.Entities
                .Select(entity => EnrichTrollEntity(
                    entity,
                    trolls,
                    guilds,
                    perspectiveGuildIds,
                    diplomacy,
                    customRelations))
                .ToArray()
        };
    }

    private static TrollViewEntity EnrichMonster(TrollViewEntity entity) =>
        IsMonster(entity)
            ? entity with
            {
                Level = MonsterLevelCalculator.GetLevel(entity.Name) ?? entity.Level,
                Family = MonsterLevelCalculator.GetFamily(entity.Name),
                MonsterBaseName = MonsterLevelCalculator.GetBaseName(entity.Name)
            }
            : entity;

    private static HashSet<int> GetPerspectiveGuildIds(int? perspectiveTrollId, Dictionary<int, PublicTroll> trolls)
    {
        if (perspectiveTrollId is not int trollId ||
            !trolls.TryGetValue(trollId, out var perspectiveTroll) ||
            perspectiveTroll is null)
        {
            return new HashSet<int>();
        }

        return GetGuildIds(perspectiveTroll.Guildes).ToHashSet();
    }

    private static bool HasNumericGuildMembership(int trollId, Dictionary<int, PublicTroll> trolls) =>
        trolls.TryGetValue(trollId, out var troll) &&
        troll?.Guildes?.Any(guild =>
            int.TryParse(guild.IDGuilde, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) == true;

    private static TrollViewEntity EnrichTrollEntity(
        TrollViewEntity entity,
        Dictionary<int, PublicTroll> trolls,
        Dictionary<int, string?>? guilds,
        HashSet<int> perspectiveGuildIds,
        DiplomacyRelations? diplomacy,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations)
    {
        if (!IsTroll(entity))
        {
            return entity;
        }

        if (!trolls.TryGetValue(entity.Id, out var troll) || troll is null)
        {
            return entity with
            {
                DiplomaticRelation = GetCustomDirectDiplomaticRelation(entity.Id, customRelations)?.ToCode()
                    ?? entity.DiplomaticRelation
            };
        }

        var race = troll.Race?.Trim();
        var relationKind = ResolveTrollRelation(entity.Id, troll, perspectiveGuildIds, diplomacy, customRelations);
        var diplomaticRelation = relationKind?.ToCode()
            ?? (diplomacy is null ? entity.DiplomaticRelation : null);

        return entity with
        {
            Name = string.IsNullOrWhiteSpace(entity.Name) ? troll.Nom : entity.Name,
            Race = race,
            ShortRaceName = string.IsNullOrEmpty(race) ? null : GetShortRaceName(race),
            Level = int.TryParse(troll.Niveau, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level)
                ? level
                : null,
            GuildName = GetGuildName(troll, guilds),
            DiplomaticRelation = diplomaticRelation
        };
    }

    private static DiplomacyRelationKind? ResolveTrollRelation(
        int trollId,
        PublicTroll troll,
        HashSet<int> perspectiveGuildIds,
        DiplomacyRelations? diplomacy,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations)
    {
        var sharesPerspectiveGuild = perspectiveGuildIds.Overlaps(GetGuildIds(troll.Guildes));
        return GetCustomDirectDiplomaticRelation(trollId, customRelations)
            ?? diplomacy?.Trolls.GetValueOrDefault(trollId)
            ?? (sharesPerspectiveGuild ? DiplomacyRelationKind.Ally : (DiplomacyRelationKind?)null)
            ?? GetCustomDiplomaticRelation(trollId, troll, customRelations)
            ?? (diplomacy is null
                ? null
                : GetDiplomaticRelation(trollId, troll, diplomacy));
    }

    private static string? GetGuildName(PublicTroll troll, Dictionary<int, string?>? guilds)
    {
        var guildNames = troll.Guildes?
            .Select(guild => GetGuildTitle(guild, guilds))
            .Where(title => !string.IsNullOrWhiteSpace(title))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        return guildNames is null ? null : string.Join(", ", guildNames);
    }

    private static string? GetGuildTitle(PublicGuild guild, Dictionary<int, string?>? guilds)
    {
        if (!int.TryParse(guild.IDGuilde, NumberStyles.Integer, CultureInfo.InvariantCulture, out var guildId) ||
            guilds is null ||
            !guilds.TryGetValue(guildId, out var guildName))
        {
            return null;
        }

        return guildName?.Trim();
    }

    public async Task<IReadOnlyList<PublicGuildDiplomacyRelation>> GetPublicGuildDiplomacyAsync(
        int? perspectiveTrollId,
        CancellationToken cancellationToken)
    {
        if (perspectiveTrollId is not int trollId)
        {
            return [];
        }

        var trolls = await GetTrollsAsync(cancellationToken);
        if (!trolls.TryGetValue(trollId, out var troll) || troll is null)
        {
            return [];
        }

        var guildIds = GetGuildIds(troll.Guildes).ToHashSet();
        if (guildIds.Count == 0)
        {
            return [];
        }

        var diplomacy = await GetDiplomacyAsync(cancellationToken);
        var guilds = await GetGuildsAsync(cancellationToken);
        return diplomacy
            .Where(entry =>
                int.TryParse(entry.ID, NumberStyles.Integer, CultureInfo.InvariantCulture, out var guildId) &&
                guildIds.Contains(guildId) &&
                (string.Equals(entry.Type, "T", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(entry.Type, "G", StringComparison.OrdinalIgnoreCase)) &&
                int.TryParse(entry.IDTroll, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            .Select(entry =>
            {
                var guildId = int.Parse(entry.ID!, NumberStyles.Integer, CultureInfo.InvariantCulture);
                var targetId = int.Parse(entry.IDTroll!, NumberStyles.Integer, CultureInfo.InvariantCulture);
                var relation = ParseDiplomaticRelation(entry.Niveau);
                if (relation is null)
                {
                    return null;
                }

                var isTroll = string.Equals(entry.Type, "T", StringComparison.OrdinalIgnoreCase);
                var targetName = isTroll
                    ? trolls.GetValueOrDefault(targetId)?.Nom
                    : guilds.GetValueOrDefault(targetId);
                return new PublicGuildDiplomacyRelation(
                    guildId,
                    guilds.GetValueOrDefault(guildId),
                    (isTroll ? DiplomacyTargetType.Troll : DiplomacyTargetType.Guild).ToCode(),
                    targetId,
                    targetName,
                    entry.Nom ?? string.Empty,
                    int.Parse(entry.Niveau!, NumberStyles.Integer, CultureInfo.InvariantCulture),
                    relation.Value.ToCode());
            })
            .Where(entry => entry is not null)
            .Select(entry => entry!)
            .OrderBy(entry => entry.GuildName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Relation)
            .ThenBy(entry => entry.TargetType)
            .ThenBy(entry => entry.TargetId)
            .ToArray();
    }

    public async Task<IReadOnlyList<TrollDiplomacyEntry>> EnrichCustomDiplomacyAsync(
        IReadOnlyList<TrollDiplomacyRelation> relations,
        CancellationToken cancellationToken)
    {
        if (relations.Count == 0)
        {
            return [];
        }

        Dictionary<int, PublicTroll>? trolls = null;
        Dictionary<int, string?>? guilds = null;
        if (relations.Any(relation => relation.TargetType == DiplomacyTargetType.Troll))
        {
            trolls = await GetTrollsAsync(cancellationToken);
        }
        if (relations.Any(relation => relation.TargetType == DiplomacyTargetType.Guild))
        {
            guilds = await GetGuildsAsync(cancellationToken);
        }

        return relations
            .Select(relation =>
            {
                var name = relation.TargetType == DiplomacyTargetType.Troll
                    ? trolls?.GetValueOrDefault(relation.TargetId)?.Nom
                    : guilds?.GetValueOrDefault(relation.TargetId);
                return new TrollDiplomacyEntry(
                    relation.TargetType.ToCode(),
                    relation.TargetId,
                    relation.Relation.ToCode(),
                    string.IsNullOrWhiteSpace(name) ? null : name.Trim());
            })
            .ToArray();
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

    private async Task<Dictionary<int, PublicTroll>> GetTrollsAsync(CancellationToken cancellationToken)
    {
        return await memoryCache.GetOrCreateAsync(TrollsCacheKey, async entry =>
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
        }) ?? throw new JsonException("The public troll directory could not be loaded.");
    }

    private async Task<IReadOnlyList<PublicDiplomacyEntry>> GetDiplomacyAsync(CancellationToken cancellationToken)
    {
        return await memoryCache.GetOrCreateAsync(DiplomacyCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
            using var response = await httpClient.GetAsync(
                DiplomacySource,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonSerializer.DeserializeAsync<List<PublicDiplomacyEntry>>(
                stream,
                JsonOptions,
                cancellationToken)
                ?? throw new JsonException("The public diplomacy directory returned an empty response.");
        }) ?? throw new JsonException("The public diplomacy directory could not be loaded.");
    }

    private static DiplomacyRelations CreateDiplomacyRelations(
        HashSet<int> perspectiveGuildIds,
        IReadOnlyList<PublicDiplomacyEntry> diplomacy)
    {
        var relations = diplomacy
            .Where(entry =>
                int.TryParse(entry.ID, NumberStyles.Integer, CultureInfo.InvariantCulture, out var guildId) &&
                perspectiveGuildIds.Contains(guildId))
            .Select(entry =>
            {
                var relation = ParseDiplomaticRelation(entry.Niveau);
                return int.TryParse(entry.IDTroll, NumberStyles.Integer, CultureInfo.InvariantCulture, out var targetId)
                    ? (Type: entry.Type, TargetId: targetId, Relation: relation)
                    : (Type: entry.Type, TargetId: -1, Relation: relation);
            })
            .Where(entry => entry.Relation is not null)
            .Select(entry => (entry.Type, entry.TargetId, Relation: entry.Relation!.Value))
            .ToArray();

        var trollRelations = BuildRelationMap(relations
            .Where(entry => string.Equals(entry.Type, "T", StringComparison.OrdinalIgnoreCase))
            .Select(entry => (entry.TargetId, entry.Relation)));
        var guildRelations = BuildRelationMap(relations
            .Where(entry => string.Equals(entry.Type, "G", StringComparison.OrdinalIgnoreCase))
            .Select(entry => (entry.TargetId, entry.Relation)));
        return new DiplomacyRelations(trollRelations, guildRelations);
    }

    private static DiplomacyRelationKind? GetDiplomaticRelation(
        int trollId,
        PublicTroll troll,
        DiplomacyRelations diplomacy)
    {
        var directRelation = diplomacy.Trolls.GetValueOrDefault(trollId);
        if (directRelation is not null)
        {
            return directRelation;
        }

        return GetStrongestRelation(GetGuildIds(troll.Guildes)
            .Select(guildId => diplomacy.Guilds.GetValueOrDefault(guildId)));
    }

    private static DiplomacyRelationKind? GetCustomDiplomaticRelation(
        int trollId,
        PublicTroll troll,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations)
    {
        if (customRelations is null || customRelations.Count == 0)
        {
            return null;
        }

        var directRelation = GetCustomDirectDiplomaticRelation(trollId, customRelations);
        if (directRelation is not null)
        {
            return directRelation;
        }

        var targetGuildIds = GetGuildIds(troll.Guildes).ToHashSet();
        return GetStrongestRelation(customRelations
            .Where(relation =>
                relation.TargetType == DiplomacyTargetType.Guild &&
                targetGuildIds.Contains(relation.TargetId))
            .Select(relation => (DiplomacyRelationKind?)relation.Relation));
    }

    private static DiplomacyRelationKind? GetCustomDirectDiplomaticRelation(
        int trollId,
        IReadOnlyList<TrollDiplomacyRelation>? customRelations) =>
        GetStrongestRelation(customRelations?
            .Where(relation =>
                relation.TargetType == DiplomacyTargetType.Troll &&
                relation.TargetId == trollId)
            .Select(relation => (DiplomacyRelationKind?)relation.Relation)
            ?? []);

    private static Dictionary<int, DiplomacyRelationKind?> BuildRelationMap(
        IEnumerable<(int TargetId, DiplomacyRelationKind Relation)> relations) =>
        relations
            .GroupBy(entry => entry.TargetId)
            .ToDictionary(
                group => group.Key,
                group => GetStrongestRelation(group.Select(entry => (DiplomacyRelationKind?)entry.Relation)));

    private static string? GetShortRaceName(string race) =>
        ShortRaceNames.GetValueOrDefault(race);

    private static DiplomacyRelationKind? ParseDiplomaticRelation(string? level)
    {
        if (!int.TryParse(level, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedLevel))
        {
            return null;
        }

        return parsedLevel <= 4 ? DiplomacyRelationKind.Ally : DiplomacyRelationKind.Enemy;
    }

    private static DiplomacyRelationKind? GetStrongestRelation(IEnumerable<DiplomacyRelationKind?> relations)
    {
        var values = relations.Where(relation => relation is not null).ToArray();
        if (values.Contains(DiplomacyRelationKind.Enemy))
        {
            return DiplomacyRelationKind.Enemy;
        }

        return values.Contains(DiplomacyRelationKind.Ally) ? DiplomacyRelationKind.Ally : (DiplomacyRelationKind?)null;
    }

    private static IEnumerable<int> GetGuildIds(IReadOnlyList<PublicGuild>? guilds) =>
        guilds?
            .Select(guild => int.TryParse(
                guild.IDGuilde,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var guildId)
                ? (int?)guildId
                : null)
            .Where(guildId => guildId.HasValue)
            .Select(guildId => guildId!.Value)
        ?? [];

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

    private sealed record PublicDiplomacyEntry(
        string? ID,
        string? Type,
        string? IDTroll,
        string? Nom,
        string? Niveau);

    private sealed record DiplomacyRelations(
        IReadOnlyDictionary<int, DiplomacyRelationKind?> Trolls,
        IReadOnlyDictionary<int, DiplomacyRelationKind?> Guilds);
}
