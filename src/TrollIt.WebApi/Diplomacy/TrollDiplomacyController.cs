using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrollIt.Application.Diplomacy;
using TrollIt.Application.Diplomacy.UseCases;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Diplomacy;

namespace TrollIt.WebApi.Diplomacy;

[ApiController]
[Authorize]
[Route("api/trolls/diplomacy")]
public sealed class TrollDiplomacyController(
    GetTrollDiplomacyUseCase getDiplomacy,
    ReplaceTrollDiplomacyUseCase replaceDiplomacy,
    IPublicTrollDirectory publicTrollDirectory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var trollId = ParseTrollId(User.FindFirstValue("troll_number"));
        var customRelations = await getDiplomacy.GetCustomRelationsAsync(userId, cancellationToken);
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

        try
        {
            await replaceDiplomacy.ExecuteAsync(userId, request.Relations, cancellationToken);
        }
        catch (InvalidTrollDiplomacyRelationException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }
        catch (DuplicateTrollDiplomacyTargetException exception)
        {
            return BadRequest(new ApiMessage(exception.Message));
        }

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
