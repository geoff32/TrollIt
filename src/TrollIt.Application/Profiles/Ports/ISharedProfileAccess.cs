namespace TrollIt.Application.Profiles.Ports;

public interface ISharedProfileAccess
{
    /// <summary>Returns the member ids of each group the viewer belongs to.</summary>
    Task<IReadOnlyList<IReadOnlyCollection<Guid>>> GetViewerGroupMembersAsync(
        Guid viewerUserId,
        CancellationToken cancellationToken);
}
