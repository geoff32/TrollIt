using TrollIt.Domain.Profiles;

namespace TrollIt.Domain.Groups;

public sealed record TrollGroupSummary(Guid Id, string Name, DateTime CreatedAt, string Role);

public sealed record TrollHuntingGroup(
    Guid Id,
    string Name,
    DateTime CreatedAt,
    string Type,
    bool CanManage,
    IReadOnlyList<HuntingGroupSharingGroup> Groups,
    IReadOnlyList<Guid> TrollUserIds);

public sealed record HuntingGroupSharingGroup(Guid Id, string Name);

public sealed record TrollGroupFavorite(string Type, Guid Id);

public sealed record TrollGroupMember(Guid UserId, string DisplayName, string TrollNumber, string Role);

public sealed record TrollGroupProfile(Guid UserId, TrollProfile Profile);

public sealed record TrollGroupInvitation(Guid Id, DateTime CreatedAt, DateTime ExpiresAt, string InviteCode);

public sealed record CreatedTrollGroupInvitation(Guid Id, string InviteCode, DateTime ExpiresAt);
