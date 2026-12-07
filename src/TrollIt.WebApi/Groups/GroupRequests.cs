using TrollIt.Domain.Groups;
using TrollIt.Domain.Profiles;
using System.ComponentModel.DataAnnotations;
using TrollIt.WebApi.Profiles;

namespace TrollIt.WebApi.Groups;

public sealed class CreateGroupRequest
{
    [Required, StringLength(GroupName.MaxLength, MinimumLength = GroupName.MinLength)]
    public required string Name { get; init; }
}

public sealed class JoinGroupRequest
{
    [Required, StringLength(64, MinimumLength = 16)]
    public required string InviteCode { get; init; }
}

public sealed class RenameGroupRequest
{
    [Required, StringLength(GroupName.MaxLength, MinimumLength = GroupName.MinLength)]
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
    TrollSituationResponse Situation)
{
    public static SharedGroupProfile From(Guid userId, TrollProfile profile) => new(
        userId,
        profile.TrollId,
        profile.Name,
        profile.Race,
        profile.ShortRaceName,
        profile.Level,
        profile.Situation.ActionPoints,
        profile.Situation.Dla,
        profile.RetrievedAt,
        new PositionResponse(profile.Situation.Position.X, profile.Situation.Position.Y, profile.Situation.Position.N),
        profile.Situation.Exhaustion,
        profile.Characteristics,
        profile.Spells,
        profile.Skills,
        profile.Flies.Select(TrollFlyResponse.From).ToArray(),
        profile.FliesRetrievedAt,
        profile.BonusMaluses,
        profile.Equipment.Select(TrollEquipmentResponse.From).ToArray(),
        profile.EquipmentRetrievedAt,
        TrollSituationResponse.From(profile.Situation));
}

public sealed record SharedTrollResponse(
    Guid UserId,
    int TrollId,
    string Name,
    string Race,
    string ShortRaceName,
    int Level,
    int ActionPoints,
    double Dla,
    TrollSituationResponse Situation,
    DateTime RetrievedAt,
    double TurnDurationMinutes,
    PositionResponse Position,
    double CurrentHealth,
    double MaximumHealth,
    double Concentration,
    TrollExhaustion Exhaustion,
    IReadOnlyList<string> Groups,
    IReadOnlyList<Guid> GroupIds,
    bool IsOwn)
{
    public static SharedTrollResponse From(SharedTrollProfile shared)
    {
        var profile = shared.Profile;
        var characteristics = profile.Characteristics;
        var situation = profile.Situation;
        return new(
            shared.UserId,
            profile.TrollId,
            profile.Name,
            profile.Race,
            profile.ShortRaceName,
            profile.Level,
            situation.ActionPoints,
            situation.Dla,
            TrollSituationResponse.From(situation),
            profile.RetrievedAt,
            Total(characteristics.Delay) + Total(characteristics.Weight),
            new PositionResponse(situation.Position.X, situation.Position.Y, situation.Position.N),
            Total(characteristics.CurrentHealth),
            Total(characteristics.MaximumHealth),
            Total(characteristics.Concentration),
            situation.Exhaustion,
            shared.Groups.Select(group => group.Name).ToArray(),
            shared.Groups.Select(group => group.Id).ToArray(),
            shared.IsOwn);
    }

    private static double Total(TrollCharacteristic characteristic) =>
        characteristic.Value + characteristic.BonusMalus + characteristic.MagicalBonusMalus;
}
