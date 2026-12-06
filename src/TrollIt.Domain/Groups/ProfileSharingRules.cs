namespace TrollIt.Domain.Groups;

public static class ProfileSharingRules
{
    /// <summary>
    /// A troll profile is shared with a viewer when its owner belongs to one of the viewer's groups.
    /// </summary>
    /// <param name="ownerUserId">User owning the troll profile.</param>
    /// <param name="viewerGroupMembers">Member ids of each group the viewer belongs to.</param>
    public static bool IsSharedWith(
        Guid ownerUserId,
        IEnumerable<IReadOnlyCollection<Guid>> viewerGroupMembers) =>
        viewerGroupMembers.Any(members => members.Contains(ownerUserId));
}
