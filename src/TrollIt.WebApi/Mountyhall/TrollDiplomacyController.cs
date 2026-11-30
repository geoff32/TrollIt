using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Infrastructure.Mountyhall;

namespace TrollIt.WebApi.Mountyhall;

[ApiController]
[Authorize]
[Route("api/auth/diplomacy")]
public sealed class TrollDiplomacyController(
    ITrollDiplomacyRepository diplomacyRepository,
    PublicTrollDirectory publicTrollDirectory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var trollId = ParseTrollId(User.FindFirstValue("troll_number"));
        var customRelations = await diplomacyRepository.GetForUserAsync(userId, cancellationToken);
        var enrichedCustomRelations = await publicTrollDirectory.EnrichCustomDiplomacyAsync(
            customRelations,
            cancellationToken);
        var guildRelations = await publicTrollDirectory.GetPublicGuildDiplomacyAsync(trollId, cancellationToken);
        return Ok(new TrollDiplomacyResponse(guildRelations, enrichedCustomRelations));
    }

    [HttpPut]
    public async Task<IActionResult> Replace(
        ReplaceTrollDiplomacyRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        if (request.Relations is null || request.Relations.Any(relation =>
                relation is null ||
                relation.TargetType is not ("T" or "G") ||
                relation.TargetId <= 0 ||
                relation.Relation is not ("ally" or "enemy")))
        {
            return BadRequest(new
            {
                message = "Chaque relation doit cibler un troll (T) ou une guilde (G), avoir un numéro positif et être alliée ou ennemie."
            });
        }

        if (request.Relations
            .GroupBy(relation => (relation.TargetType, relation.TargetId))
            .Any(group => group.Count() > 1))
        {
            return BadRequest(new { message = "Une cible ne peut apparaître qu’une seule fois dans la diplomatie personnalisée." });
        }

        await diplomacyRepository.ReplaceForUserAsync(userId, request.Relations, cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static int? ParseTrollId(string? trollNumber) =>
        int.TryParse(trollNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out var trollId)
            ? trollId
            : null;
}

public sealed record ReplaceTrollDiplomacyRequest(IReadOnlyList<TrollDiplomacyRelation> Relations);

public sealed record TrollDiplomacyResponse(
    IReadOnlyList<PublicGuildDiplomacyRelation> GuildRelations,
    IReadOnlyList<TrollDiplomacyEntry> CustomRelations);
