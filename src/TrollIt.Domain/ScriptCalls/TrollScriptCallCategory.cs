namespace TrollIt.Domain.ScriptCalls;

public enum TrollScriptCallCategory
{
    Dynamic,
    Static,
    Counters
}

public sealed class TrollScriptCallLimitExceededException(TrollScriptCallCategory category)
    : Exception($"The {category} MountyHall public script call limit has been reached.")
{
    public TrollScriptCallCategory Category { get; } = category;
}

public static class TrollScriptCallCategories
{
    public static TrollScriptCallCategory GetCategory(string scriptName)
    {
        var name = Path.GetFileNameWithoutExtension(scriptName);
        return name.ToUpperInvariant() switch
        {
            "SP_PROFIL2" or "SP_PROFIL3" or "SP_PROFIL4" or "SP_VUE2" or
                "SP_EVENEMENT" or "SP_EVENEMENTPAGE" or "SP_PROFILPUBLIC2" or
                "SP_APTITUDE2" or "SP_APTITUDES2" or "SP_ACTIONSPROG" or
                "SP_BONUSMALUS" or "SP_CARACT" => TrollScriptCallCategory.Dynamic,
            "SP_EQUIPEMENT" or "SP_MOUCHE" or "SP_GIGOTS" or "SP_TANIERES" or
                "SP_GOWAPS" or "SP_LISTESDEVENTE" or "SP_LISTESDEVENTE2" or
                "SP_GRANDESTANIERES" or "SP_CONSIGNES" or "SP_DISTINCTIONS" =>
                TrollScriptCallCategory.Static,
            "SP_APPELS" => TrollScriptCallCategory.Counters,
            _ => throw new InvalidOperationException($"Unknown MountyHall public script '{scriptName}'.")
        };
    }
}
