using Microsoft.AspNetCore.Mvc;
using TrollIt.Domain.ScriptCalls;

namespace TrollIt.WebApi.Auth;

public static class AuthResponses
{
    public static IActionResult TooManyRequests(TrollScriptCallLimitExceededException exception)
    {
        var category = exception.Category switch
        {
            TrollScriptCallCategory.Dynamic => "dynamiques",
            TrollScriptCallCategory.Static => "statiques",
            TrollScriptCallCategory.Counters => "compteurs d’appels",
            _ => throw new ArgumentOutOfRangeException(nameof(exception))
        };
        return new ObjectResult(new
        {
            message = $"La limite d’appels aux scripts publics MountyHall pour la catégorie {category} est atteinte. Réessayez lorsque des appels auront quitté la fenêtre des dernières 24 heures."
        })
        {
            StatusCode = StatusCodes.Status429TooManyRequests
        };
    }
}
