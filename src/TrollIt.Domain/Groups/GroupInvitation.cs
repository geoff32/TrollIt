namespace TrollIt.Domain.Groups;

/// <summary>
/// Invitation owned by a troll group. Only the hash of the invite code is held by the domain.
/// </summary>
public sealed record GroupInvitation(Guid Id, string InviteCodeHash, DateTime CreatedAt, DateTime ExpiresAt)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

    public static GroupInvitation Issue(Guid id, string inviteCodeHash, DateTime createdAt) =>
        new(id, inviteCodeHash, createdAt, createdAt.Add(Lifetime));

    public bool IsActive(DateTime now) => ExpiresAt > now;
}
