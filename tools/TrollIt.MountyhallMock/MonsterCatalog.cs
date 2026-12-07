using System.Reflection;
using System.Text.Json;
using TrollIt.Domain.Monsters;

namespace TrollIt.MountyhallMock;

// Génère des noms de monstres valides pour MonsterLevelCalculator à partir de monstres.json et templates.json.
internal static class MonsterCatalog
{
    // Copie de MonsterLevelCalculator.AgesByFamily (privé dans le Domain).
    private static readonly IReadOnlyDictionary<string, string[]> AgesByFamily =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Insecte"] = ["Larve", "Immature", "Juvénile", "Imago", "Développé", "Mûr", "Accompli", "Achevé"],
            ["Animal"] = ["Bébé", "Enfançon", "Jeune", "Adulte", "Mature", "Chef de harde", "Ancien", "Ancêtre"],
            ["Démon"] = ["Initial", "Novice", "Mineur", "Favori", "Majeur", "Supérieur", "Suprême", "Ultime"],
            ["Humanoïde"] = ["Nouveau", "Jeune", "Adulte", "Vétéran", "Briscard", "Doyen", "Légendaire", "Mythique"],
            ["Monstre"] = ["Nouveau", "Jeune", "Adulte", "Vétéran", "Briscard", "Doyen", "Légendaire", "Mythique"],
            ["Mort-Vivant"] = ["Naissant", "Récent", "Ancien", "Vénérable", "Séculaire", "Antique", "Ancestral", "Antédiluvien"]
        };

    public static IReadOnlyList<Entity> Generate(Random random, int count, int firstId)
    {
        var monsters = ReadNames("TrollIt.Domain.monstres.json", json => (
                Name: json.GetProperty("name").GetString()!,
                Family: json.GetProperty("family").GetString()!))
            .ToArray();
        var templates = ReadNames("TrollIt.Domain.templates.json", json => (
                Name: json.GetProperty("name").GetString()!,
                Family: (string?)null))
            .Select(t => t.Name)
            .ToArray();

        var entities = new List<Entity>();
        var id = firstId;
        while (entities.Count < count)
        {
            var monster = monsters[random.Next(monsters.Length)];
            var name = BuildName(random, monster.Name, monster.Family, templates);
            if (MonsterLevelCalculator.GetLevel(name) is null)
            {
                continue;
            }

            var x = random.Next(-100, 101);
            var y = random.Next(-100, 101);
            var n = -random.Next(51);
            entities.Add(new Entity(id++, name, x, y, n));
        }

        return entities;
    }

    private static string BuildName(Random random, string monsterName, string family, IReadOnlyList<string> templates)
    {
        var name = monsterName;
        if (random.Next(2) == 0)
        {
            var template = templates[random.Next(templates.Count)];
            name = random.Next(2) == 0 ? $"{template} {monsterName}" : $"{monsterName} {template}";
        }

        if (AgesByFamily.TryGetValue(family, out var ages) && random.Next(3) > 0)
        {
            name = $"{name} [{ages[random.Next(ages.Length)]}]";
        }

        return name;
    }

    private static IEnumerable<T> ReadNames<T>(string resourceName, Func<JsonElement, T> map)
    {
        using var stream = Assembly.GetAssembly(typeof(MonsterLevelCalculator))!
            .GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Ressource introuvable : {resourceName}");
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.EnumerateArray().Select(map).ToArray();
    }
}
