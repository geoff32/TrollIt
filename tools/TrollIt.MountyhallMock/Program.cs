using System.Text;
using System.Text.Json;
using TrollIt.MountyhallMock;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var data = MockData.Create();
var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

const string Password = "mock";
const string PlainText = "text/plain";

IResult Authorize(int? numero, string? password, Func<IResult> ok)
{
    if (numero is null || !data.Trolls.ContainsKey(numero.Value))
    {
        return Results.Text("Erreur : Troll inconnu", PlainText, Encoding.UTF8);
    }

    return password == Password
        ? ok()
        : Results.Text("Erreur : Mot de passe incorrect", PlainText, Encoding.UTF8);
}

app.MapGet("/SP_Profil4.php", (int? Numero, string? Motdepasse) =>
    Authorize(Numero, Motdepasse, () => Results.Json(data.BuildProfile(Numero!.Value), jsonOptions)));

app.MapGet("/SP_Bonusmalus.php", (int? Numero, string? Motdepasse) =>
    Authorize(Numero, Motdepasse, () =>
        Results.Text(string.Join('\n', data.BonusMalus(Numero!.Value)), PlainText, Encoding.UTF8)));

app.MapGet("/SP_Equipement.php", (int? Numero, string? Motdepasse) =>
    Authorize(Numero, Motdepasse, () =>
        Results.Text(string.Join('\n', data.Equipment(Numero!.Value)), PlainText, Encoding.UTF8)));

app.MapGet("/SP_Mouche.php", (int? Numero, string? Motdepasse) =>
    Authorize(Numero, Motdepasse, () =>
        Results.Text(string.Join('\n', data.Flies(Numero!.Value)), PlainText, Encoding.UTF8)));

app.MapGet("/SP_Vue2.php", (int? Numero, string? Motdepasse) =>
    Authorize(Numero, Motdepasse, () => Results.Text(data.View(Numero!.Value), PlainText, Encoding.UTF8)));

// Flux publics (FTP) : mêmes noms de fichiers que ftp.mountyhall.com.
app.MapGet("/Public_Trolls3.json", () => Results.Json(data.PublicTrolls(), jsonOptions));
app.MapGet("/Public_Guildes.json", () => Results.Json(data.PublicGuilds(), jsonOptions));
app.MapGet("/Public_Diplomatie.json", () => Results.Json(data.PublicDiplomacy(), jsonOptions));

app.MapGet("/", () => Results.Text(
    $"Mock Mountyhall. Mot de passe commun : '{Password}'. Trolls : {string.Join(", ", data.Trolls.Keys)}",
    PlainText, Encoding.UTF8));

await app.RunAsync();

namespace TrollIt.MountyhallMock
{
    internal sealed record Troll(
        int Id,
        string Name,
        string Race,
        string ShortRace,
        int Level,
        int GuildId,
        string GuildTitle,
        int X,
        int Y,
        int N,
        int Pv,
        int PvMax,
        int Att,
        int Esq,
        int Deg,
        int Reg,
        int Vue,
        int Rm,
        int Arm,
        int Pa,
        int Dla);

    internal sealed record Entity(int Id, string Name, int X, int Y, int N);

    internal sealed record DiplomacyRow(int GuildId, string Type, int TargetId, string TargetName, int Level);

    internal sealed class MockData
    {
        public required IReadOnlyDictionary<int, Troll> Trolls { get; init; }
        public required IReadOnlyDictionary<int, string> Guilds { get; init; }
        public required IReadOnlyList<Entity> Monsters { get; init; }
        public required IReadOnlyList<Entity> Treasures { get; init; }
        public required IReadOnlyList<Entity> Places { get; init; }
        public required IReadOnlyList<Entity> Mushrooms { get; init; }
        public required IReadOnlyList<DiplomacyRow> Diplomacy { get; init; }

        public static MockData Create()
        {
            // Source unique : profils, vues et flux FTP en dérivent pour rester cohérents.
            var world = new Random(2026);
            var trolls = new[]
            {
                new Troll(1001, "Gorbak", "Kastar", "K", 12, 501, "Chef de guerre", 10, 12, -1, 120, 120, 38, 22, 30, 18, 4, 3, 2, 10, 1800),
                new Troll(1002, "Mirwen", "Skrim", "S", 9, 501, "Éclaireur", 11, 12, -1, 80, 90, 30, 28, 22, 20, 6, 2, 1, 9, 1800),
                new Troll(1003, "Thrak", "Durakuir", "D", 14, 502, "Brise-lame", 14, 9, -1, 150, 150, 45, 25, 36, 16, 3, 4, 3, 10, 1800),
                new Troll(1004, "Lysande", "Tomawak", "T", 11, 501, "Conseillère", 9, 13, -25, 95, 100, 20, 26, 18, 22, 50, 5, 1, 10, 1800),
                new Troll(1005, "Ragnok", "Kauriass", "A", 7, 502, "Mineur", 15, 8, -1, 70, 84, 24, 18, 24, 30, 2, 2, 4, 11, 1800),
                new Troll(1006, "Ozmir", "Nkrwapu", "N", 10, 501, "Veilleur", 12, 10, -1, 105, 105, 28, 24, 26, 18, 5, 3, 2, 10, 1800),
                new Troll(1007, "Kragoth", "Kroneck", "O", 13, 502, "Brise-lame", 13, 11, -1, 140, 145, 42, 20, 34, 14, 3, 4, 3, 10, 1800),
                new Troll(1008, "Vessara", "Skivark", "V", 8, 501, "Cartographe", 9, 11, -1, 75, 80, 18, 30, 16, 24, 7, 2, 1, 9, 1800),
                new Troll(1009, "Brum", "Kastar", "K", 5, 501, "Apprenti", 16, 11, -1, 55, 60, 16, 16, 18, 14, 3, 1, 1, 12, 1800),
                new Troll(1010, "Zyrka", "Skrim", "S", 11, 502, "Pisteuse", 8, 9, -1, 90, 95, 26, 32, 20, 16, 8, 3, 2, 9, 1800),
                new Troll(1011, "Hodrun", "Durakuir", "D", 9, 502, "Forgeron", 12, 8, -1, 100, 100, 30, 16, 28, 26, 2, 3, 3, 10, 1800),
                new Troll(1012, "Ysolde", "Tomawak", "T", 6, 501, "Herboriste", 11, 14, -1, 65, 70, 14, 22, 12, 26, 50, 2, 1, 11, 1800),
            };

            return new MockData
            {
                Trolls = trolls.ToDictionary(t => t.Id),
                Guilds = new Dictionary<int, string> { [501] = "Les Loups", [502] = "Les Corbeaux" },
                Monsters = MonsterCatalog.Generate(world, 120, 5001),
                Treasures = RandomElements(world, 6001, 40, ["Coffre ancien", "Coffre scellé", "Trésor enfoui", "Bourse de cuir"]),
                Places = RandomElements(world, 7001, 25, ["Taverne du Corbeau", "Forge naine", "Temple oublié", "Puits sans fond", "Bibliothèque souterraine"]),
                Mushrooms = RandomElements(world, 8001, 60, ["Champignon lumineux", "Amanite phalloïde", "Girolle d'ombre", "Morille sanglante"]),
                Diplomacy =
                [
                    new DiplomacyRow(501, "G", 502, "Les Corbeaux", 2),
                    new DiplomacyRow(501, "T", 1003, "Thrak", 7),
                    new DiplomacyRow(502, "T", 1001, "Gorbak", 7),
                    new DiplomacyRow(502, "T", 1005, "Ragnok", 3),
                    new DiplomacyRow(501, "T", 1006, "Ozmir", 2),
                    new DiplomacyRow(502, "T", 1007, "Kragoth", 6),
                    new DiplomacyRow(501, "T", 1009, "Brum", 1),
                ],
            };
        }

        public object BuildProfile(int id)
        {
            var t = Trolls[id];
            return new
            {
                Troll = new { Id = t.Id, Nom = t.Name, Race = t.Race, RaceNomCourt = t.ShortRace, Niveau = t.Level },
                Situation = new
                {
                    X = t.X,
                    Y = t.Y,
                    N = t.N,
                    Dla = t.Dla,
                    Pa = t.Pa,
                    Fatigue = new { Car = 0, Bm = 0 },
                    NbEsq = 0,
                    Camouflage = false,
                    Invisible = false,
                    Intangible = false,
                    NbCA = 0,
                    NbParades = 0,
                    nbTouche = 0,
                    Glue = false,
                    ATerre = false,
                    Course = 0,
                    Levitation = 0,
                    dirRetraites = "",
                },
                Caracs = new
                {
                    Att = Car(t.Att),
                    Esq = Car(t.Esq),
                    Deg = Car(t.Deg),
                    Reg = Car(t.Reg),
                    PvMax = Car(t.PvMax),
                    PvActuels = Car(t.Pv),
                    Vue = Car(t.Vue),
                    Rm = Car(t.Rm),
                    Mm = Car(t.Rm),
                    Arm = Car(t.Arm),
                    Dla = Car(t.Dla),
                    Poids = Car(60),
                    Concentration = Car(0),
                },
                Sorts = Array.Empty<object>(),
                Competences = Array.Empty<object>(),
            };

            static object Car(int value) => new { Car = value, Bmp = 0, Bmm = 0 };
        }

        public IEnumerable<string> BonusMalus(int id)
        {
            var t = Trolls[id];
            yield return $"Crobate;Fly;Attaque +1;{t.Level}";
            yield return "Bénédiction;Sort;Vue +1;3";
        }

        public IEnumerable<string> Equipment(int id)
        {
            var t = Trolls[id];
            // Positions : 1 = arme, 2 = armure, 3 = bouclier, 4 = casque.
            yield return $"{id * 10 + 1};1;Arme;oui;Épée courte;0;Lame d'acier équilibrée;4;{t.Level * 2}";
            yield return $"{id * 10 + 2};2;Armure;oui;Cotte de mailles;0;Maillons serrés;12;{t.Level * 3}";
            yield return $"{id * 10 + 3};3;Bouclier;non;Targe en bois;0;Bois de chêne;5;20";
            yield return $"{id * 10 + 4};4;Casque;oui;Heaume léger;0;Fer poli;3;18";
        }

        public IEnumerable<string> Flies(int id)
        {
            var t = Trolls[id];
            yield return $"{id * 100 + 1};Crobate n°1;Crobate;{t.Level};Present";
        }

        public string View(int id)
        {
            var sb = new StringBuilder();
            var origin = Trolls[id];
            // Portée verticale : moitié de la vue horizontale (au moins 1 niveau).
            var verticalSight = Math.Max(1, origin.Vue / 2);
            bool InSight(Entity e) =>
                Math.Abs(e.X - origin.X) <= origin.Vue &&
                Math.Abs(e.Y - origin.Y) <= origin.Vue &&
                Math.Abs(e.N - origin.N) <= verticalSight;

            sb.AppendLine("#DEBUT ORIGINE");
            sb.AppendLine($"{origin.Vue};{origin.X};{origin.Y};{origin.N}");
            sb.AppendLine("#FIN ORIGINE");

            sb.AppendLine("#DEBUT TROLLS");
            foreach (var troll in Trolls.Values.Where(t => InSight(new Entity(t.Id, t.Name, t.X, t.Y, t.N))))
            {
                sb.AppendLine($"{troll.Id};{troll.Name};{troll.X};{troll.Y};{troll.N}");
            }
            sb.AppendLine("#FIN TROLLS");

            AppendSection(sb, "MONSTRES", Monsters.Where(InSight));
            AppendSection(sb, "TRESORS", Treasures.Where(InSight));
            AppendSection(sb, "LIEUX", Places.Where(InSight));
            AppendSection(sb, "CHAMPIGNONS", Mushrooms.Where(InSight));
            return sb.ToString();
        }

        private static Entity[] RandomElements(Random random, int firstId, int count, string[] names) =>
            Enumerable.Range(0, count)
                .Select(i => new Entity(
                    firstId + i,
                    names[random.Next(names.Length)],
                    random.Next(-100, 101),
                    random.Next(-100, 101),
                    -random.Next(51)))
                .ToArray();

        public object PublicTrolls() => Trolls.Values.ToDictionary(
            t => t.Id.ToString(),
            t => (object)new
            {
                Nom = t.Name,
                Race = t.Race,
                Niveau = t.Level.ToString(),
                Guildes = new[] { new { IDGuilde = t.GuildId.ToString(), Titre = t.GuildTitle } },
            });

        public object PublicGuilds() => Guilds
            .Select(g => new { ID = g.Key.ToString(), Nom = g.Value })
            .ToArray();

        public object PublicDiplomacy() => Diplomacy
            .Select(d => new
            {
                ID = d.GuildId.ToString(),
                Type = d.Type,
                IDTroll = d.TargetId.ToString(),
                Nom = d.TargetName,
                Niveau = d.Level.ToString(),
            })
            .ToArray();

        private static void AppendSection(StringBuilder sb, string name, IEnumerable<Entity> rows)
        {
            sb.AppendLine($"#DEBUT {name}");
            foreach (var row in rows)
            {
                sb.AppendLine($"{row.Id};{row.Name};{row.X};{row.Y};{row.N}");
            }
            sb.AppendLine($"#FIN {name}");
        }
    }
}
