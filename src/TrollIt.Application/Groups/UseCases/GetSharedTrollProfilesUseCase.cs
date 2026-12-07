using TrollIt.Application.Profiles.UseCases;
using TrollIt.Domain.Groups;
using TrollIt.Domain.Profiles;

namespace TrollIt.Application.Groups.UseCases;

public sealed class GetSharedTrollProfilesUseCase(
    GetTrollGroupsUseCase getGroups,
    GetTrollGroupProfilesUseCase getProfiles,
    GetTrollProfileUseCase getOwnProfile)
{
    /// <summary>
    /// Returns the viewer's own profile (when one exists) followed by the profiles shared with the viewer's groups,
    /// each with the groups sharing it.
    /// </summary>
    public async Task<IReadOnlyList<SharedTrollProfile>> GetAsync(Guid viewerUserId, CancellationToken cancellationToken)
    {
        var result = new List<SharedTrollProfile>();
        var ownProfile = await getOwnProfile.ExecuteAsync(viewerUserId, cancellationToken);
        if (ownProfile is not null)
        {
            result.Add(new SharedTrollProfile(viewerUserId, ownProfile, [], IsOwn: true));
        }

        var groups = await getGroups.GetForUserAsync(viewerUserId, cancellationToken);
        var sharedByUser = new Dictionary<Guid, (TrollProfile Profile, List<TrollGroupSummary> Groups)>();

        foreach (var group in groups)
        {
            var profiles = await getProfiles.GetAsync(group.Id, viewerUserId, cancellationToken);
            foreach (var groupProfile in profiles)
            {
                if (groupProfile.UserId == viewerUserId)
                {
                    continue;
                }

                if (!sharedByUser.TryGetValue(groupProfile.UserId, out var shared))
                {
                    shared = (groupProfile.Profile, []);
                    sharedByUser[groupProfile.UserId] = shared;
                }

                shared.Groups.Add(group);
            }
        }

        result.AddRange(sharedByUser.Select(entry =>
            new SharedTrollProfile(entry.Key, entry.Value.Profile, entry.Value.Groups, IsOwn: false)));
        return result;
    }
}
