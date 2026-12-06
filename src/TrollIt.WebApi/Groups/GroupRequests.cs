using TrollIt.Domain.Profiles;
using System.ComponentModel.DataAnnotations;
using TrollIt.WebApi.Profiles;

namespace TrollIt.WebApi.Groups;

public sealed class CreateGroupRequest
{
    [Required, StringLength(64, MinimumLength = 2)]
    public required string Name { get; init; }
}

public sealed class JoinGroupRequest
{
    [Required, StringLength(64, MinimumLength = 16)]
    public required string InviteCode { get; init; }
}

public sealed class RenameGroupRequest
{
    [Required, StringLength(64, MinimumLength = 2)]
    public required string Name { get; init; }
}

public sealed class TransferOwnershipRequest
{
    [Required]
    public required Guid NewOwnerUserId { get; init; }
}

public sealed class SetGroupMemberRoleRequest
{
    [Required]
    public required string Role { get; init; }
}

public sealed record SharedGroupProfile(
    Guid UserId,
    int TrollId,
    string Name,
    string Race,
    string ShortRaceName,
    int Level,
    int ActionPoints,
    double Dla,
    DateTime RetrievedAt,
    PositionResponse Position,
    TrollExhaustion Exhaustion,
    TrollCharacteristics Characteristics,
    IReadOnlyList<TrollTalent> Spells,
    IReadOnlyList<TrollTalent> Skills,
    IReadOnlyList<TrollFlyResponse> Flies,
    DateTime? FliesRetrievedAt,
    IReadOnlyList<TrollBonusMalus> BonusMaluses,
    IReadOnlyList<TrollEquipmentResponse> Equipment,
    DateTime? EquipmentRetrievedAt,
    TrollSituationResponse Situation);
