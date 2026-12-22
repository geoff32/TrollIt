using TrollIt.Domain.Profiles;
using System.Globalization;
using System.Net;
using TrollIt.Infrastructure.Profiles;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Map;
using TrollIt.Domain.Views;
using TrollIt.Application.ScriptCalls.Ports;

namespace TrollIt.Infrastructure.Views;

internal sealed class MountyhallViewService(
    HttpClient httpClient,
    ITrollScriptCallCounter scriptCallCounter) : ITrollViewService
{
    private const string ViewScriptName = "SP_Vue2.php";
    private static readonly Dictionary<string, string> Categories = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TROLLS"] = "troll",
        ["MONSTRES"] = "monstre",
        ["TRESORS"] = "tresor",
        ["LIEUX"] = "lieu",
        ["CHAMPIGNONS"] = "champignon"
    };

    public async Task<TrollView> GetViewAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.IncrementAsync(trollNumber, ViewScriptName, cancellationToken);
        var uri = $"{ViewScriptName}?Numero={Uri.EscapeDataString(trollNumber)}" +
                  $"&Motdepasse={Uri.EscapeDataString(restrictedPassword)}&Tresors=1&Lieux=1&Champignons=1";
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

        return ParseView(content);
    }

    private static TrollView ParseView(string content)
    {
        var entities = new List<TrollViewEntity>();
        TrollViewOrigin? origin = null;
        string? activeSection = null;

        foreach (var rawLine in content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("#DEBUT ", StringComparison.OrdinalIgnoreCase))
            {
                activeSection = OpenSection(line, activeSection);
                continue;
            }
            if (line.StartsWith("#FIN ", StringComparison.OrdinalIgnoreCase))
            {
                CloseSection(line, activeSection);
                activeSection = null;
                continue;
            }

            if (activeSection is null || string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (string.Equals(activeSection, "ORIGINE", StringComparison.OrdinalIgnoreCase))
            {
                origin = ParseOriginRow(line, origin);
                continue;
            }

            if (Categories.TryGetValue(activeSection, out var category))
            {
                entities.Add(ParseEntity(line, category));
            }
        }

        if (activeSection is not null)
        {
            throw new FormatException($"The view script did not close section '{activeSection}'.");
        }
        if (origin is null)
        {
            throw new FormatException("The view script did not return an origin row.");
        }

        return new TrollView(entities, origin, DateTime.UtcNow);
    }

    private static string OpenSection(string line, string? activeSection)
    {
        if (activeSection is not null)
        {
            throw new FormatException($"The view script started section '{line[7..]}' before closing '{activeSection}'.");
        }

        return line[7..].Trim();
    }

    private static void CloseSection(string line, string? activeSection)
    {
        var closingSection = line[5..].Trim();
        if (!string.Equals(activeSection, closingSection, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"The view script closed section '{closingSection}' while '{activeSection}' was active.");
        }
    }

    private static TrollViewOrigin ParseOriginRow(string line, TrollViewOrigin? existingOrigin)
    {
        if (existingOrigin is not null)
        {
            throw new FormatException("The view script returned more than one origin row.");
        }

        return ParseOrigin(line);
    }

    private static TrollViewEntity ParseEntity(string line, string category)
    {
        var fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (fields.Length < 4)
        {
            throw new FormatException($"The view script returned an invalid {category} row.");
        }

        var hasName = fields.Length > 4;
        var lastCoordinateIndex = fields.Length - 1;
        return new TrollViewEntity(
            ParseInteger(fields[0]),
            hasName ? string.Join(';', fields[1..^3]) : null,
            new MapPosition(
                ParseInteger(fields[lastCoordinateIndex - 2]),
                ParseInteger(fields[lastCoordinateIndex - 1]),
                ParseInteger(fields[lastCoordinateIndex])),
            category);
    }

    private static TrollViewOrigin ParseOrigin(string line)
    {
        var fields = line.Split(';', StringSplitOptions.TrimEntries);
        if (fields.Length != 4 ||
            !double.TryParse(fields[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var horizontalSight))
        {
            throw new FormatException("The view script returned an invalid origin row.");
        }

        return new TrollViewOrigin(
            horizontalSight,
            new MapPosition(
                ParseInteger(fields[1]),
                ParseInteger(fields[2]),
                ParseInteger(fields[3])));
    }

    private static int ParseInteger(string value)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
        {
            throw new FormatException($"The view script returned an invalid coordinate or identifier: '{value}'.");
        }

        return parsed;
    }
}
