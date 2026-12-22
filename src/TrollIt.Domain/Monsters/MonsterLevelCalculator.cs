using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TrollIt.Domain.Monsters;

public static partial class MonsterLevelCalculator
{
    private static readonly Lazy<MonsterData> Data = new(LoadData);
    private static readonly Dictionary<string, string[]> AgesByFamily =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Insecte"] = ["Larve", "Immature", "Juvénile", "Imago", "Développé", "Mûr", "Accompli", "Achevé"],
            ["Animal"] = ["Bébé", "Enfançon", "Jeune", "Adulte", "Mature", "Chef de harde", "Ancien", "Ancêtre"],
            ["Démon"] = ["Initial", "Novice", "Mineur", "Favori", "Majeur", "Supérieur", "Suprême", "Ultime"],
            ["Humanoïde"] = ["Nouveau", "Jeune", "Adulte", "Vétéran", "Briscard", "Doyen", "Légendaire", "Mythique"],
            ["Monstre"] = ["Nouveau", "Jeune", "Adulte", "Vétéran", "Briscard", "Doyen", "Légendaire", "Mythique"],
            ["Mort-Vivant"] = ["Naissant", "Récent", "Ancien", "Vénérable", "Séculaire", "Antique", "Ancestral", "Antédiluvien"]
        };
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static int? GetLevel(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var (creatureName, age) = ExtractAge(name.Trim());
        var normalizedName = Normalize(creatureName);
        var gowapName = ArchiPrefixRegex().Replace(creatureName, string.Empty, 1).Trim();
        if (Normalize(gowapName).StartsWith("gowap ", StringComparison.Ordinal))
        {
            return 1;
        }

        if (normalizedName == "archi-spectre")
        {
            var archSpectreLevel = Calculate("Spectre", "Spectral", age);
            if (archSpectreLevel is not null)
            {
                return archSpectreLevel;
            }
        }

        var archiMatch = ArchiPrefixRegex().Match(creatureName);
        if (archiMatch.Success)
        {
            var archiName = archiMatch.Groups[1].Value.Trim();
            var archiLevel = Calculate(archiName, archiName, age);
            if (archiLevel is not null)
            {
                return archiLevel;
            }
        }

        if (Data.Value.MonstersByName.TryGetValue(normalizedName, out var exactMonster))
        {
            return Calculate(exactMonster.Name, null, age);
        }

        return Data.Value.MonsterTemplateMatches.TryGetValue(normalizedName, out var match)
            ? Calculate(match.MonsterName, match.TemplateName, age)
            : null;
    }

    public static string? GetFamily(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var (creatureName, _) = ExtractAge(name.Trim());
        var normalizedName = Normalize(creatureName);
        var data = Data.Value;

        if (normalizedName == "archi-spectre")
        {
            return data.MonstersByName.GetValueOrDefault(Normalize("Spectre"))?.Family;
        }

        var archiMatch = ArchiPrefixRegex().Match(creatureName);
        if (archiMatch.Success &&
            data.MonstersByName.TryGetValue(Normalize(archiMatch.Groups[1].Value.Trim()), out var archiMonster))
        {
            return archiMonster.Family;
        }

        if (data.MonstersByName.TryGetValue(normalizedName, out var exactMonster))
        {
            return exactMonster.Family;
        }

        return data.MonsterTemplateMatches.TryGetValue(normalizedName, out var templateMatch)
            ? data.MonstersByName.GetValueOrDefault(Normalize(templateMatch.MonsterName))?.Family
            : null;
    }

    public static string? GetBaseName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var (creatureName, _) = ExtractAge(name.Trim());
        var normalizedName = Normalize(creatureName);
        var data = Data.Value;

        if (normalizedName == "archi-spectre")
        {
            return "Spectre";
        }

        var archiMatch = ArchiPrefixRegex().Match(creatureName);
        if (archiMatch.Success &&
            data.MonstersByName.TryGetValue(Normalize(archiMatch.Groups[1].Value.Trim()), out var archiMonster))
        {
            return archiMonster.Name;
        }

        if (data.MonstersByName.TryGetValue(normalizedName, out var exactMonster))
        {
            return exactMonster.Name;
        }

        return data.MonsterTemplateMatches.TryGetValue(normalizedName, out var templateMatch)
            ? templateMatch.MonsterName
            : null;
    }

    private static int? Calculate(string monsterName, string? templateName, string? age)
    {
        var data = Data.Value;
        if (!data.MonstersByName.TryGetValue(Normalize(monsterName), out var monster))
        {
            return null;
        }

        if (Normalize(monster.Name).StartsWith("gowap ", StringComparison.Ordinal))
        {
            return 1;
        }

        var ageModifier = GetAgeModifier(age, monster.Family);
        if (ageModifier is null)
        {
            return null;
        }

        var templateModifier = 0;
        if (templateName is not null)
        {
            if (!data.TemplatesByName.TryGetValue(Normalize(templateName), out var template))
            {
                return null;
            }

            templateModifier = template.LevelModifier;
        }

        return monster.BaseLevel + templateModifier + ageModifier.Value;
    }

    private static int? GetAgeModifier(string? age, string family)
    {
        if (age is null)
        {
            return 0;
        }

        if (!AgesByFamily.TryGetValue(family, out var ages))
        {
            return null;
        }

        var normalizedAge = Normalize(age);
        for (var index = 0; index < ages.Length; index++)
        {
            if (Normalize(ages[index]) == normalizedAge)
            {
                return index;
            }
        }

        return null;
    }

    private static (string CreatureName, string? Age) ExtractAge(string name)
    {
        if (!name.EndsWith(']'))
        {
            return (name, null);
        }

        var ageStart = name.LastIndexOf(" [", StringComparison.Ordinal);
        if (ageStart < 0)
        {
            return (name, null);
        }

        return (name[..ageStart].Trim(), name[(ageStart + 2)..^1].Trim());
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var withoutDiacritics = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                withoutDiacritics.Append(character);
            }
        }

        var normalized = withoutDiacritics
            .ToString()
            .Replace('’', '\'')
            .Replace('‘', '\'');
        return WhitespaceRegex().Replace(normalized, " ").Trim().ToLowerInvariant();
    }

    private static MonsterData LoadData()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var monsters = DeserializeResource<MonsterDefinition[]>(assembly, "TrollIt.Domain.monstres.json");
        var templates = DeserializeResource<TemplateDefinition[]>(assembly, "TrollIt.Domain.templates.json");
        var monstersByName = monsters.ToDictionary(monster => Normalize(monster.Name), StringComparer.Ordinal);
        var templatesByName = templates.ToDictionary(template => Normalize(template.Name), StringComparer.Ordinal);
        var monsterTemplateMatches = new Dictionary<string, MonsterTemplateMatch>(StringComparer.Ordinal);

        foreach (var monsterName in monsters.Select(m => m.Name))
        {
            var baseName = Normalize(monsterName);
            foreach (var templateName in templates.Select(t => t.Name))
            {
                var normalizedTemplateName = Normalize(templateName);
                var match = new MonsterTemplateMatch(monsterName, templateName, baseName.Length + normalizedTemplateName.Length);
                AddMatch($"{normalizedTemplateName} {baseName}", match);
                AddMatch($"{baseName} {normalizedTemplateName}", match);
            }
        }

        return new MonsterData(monstersByName, templatesByName, monsterTemplateMatches);

        void AddMatch(string fullName, MonsterTemplateMatch match)
        {
            if (!monsterTemplateMatches.TryGetValue(fullName, out var currentMatch) ||
                currentMatch.MatchLength < match.MatchLength)
            {
                monsterTemplateMatches[fullName] = match;
            }
        }
    }

    private static T DeserializeResource<T>(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded monster data resource '{resourceName}' was not found.");
        return JsonSerializer.Deserialize<T>(stream, JsonOptions)
            ?? throw new JsonException($"Embedded monster data resource '{resourceName}' was empty.");
    }

    [GeneratedRegex(@"^Archi-(.+)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ArchiPrefixRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    private sealed record MonsterDefinition(string Name, string Family, int BaseLevel);
    private sealed record TemplateDefinition(string Name, int LevelModifier);
    private sealed record MonsterTemplateMatch(string MonsterName, string TemplateName, int MatchLength);
    private sealed record MonsterData(
        IReadOnlyDictionary<string, MonsterDefinition> MonstersByName,
        IReadOnlyDictionary<string, TemplateDefinition> TemplatesByName,
        IReadOnlyDictionary<string, MonsterTemplateMatch> MonsterTemplateMatches);
}
