using TrollIt.Application.Profiles;
using TrollIt.Application.Views.Ports;
using TrollIt.Domain.Views;

namespace TrollIt.Application.Views.UseCases;

public sealed class GetSharedTrollViewUseCase(
    SharedProfileOwnerLocator sharedOwners,
    ITrollViewRepository viewRepository)
{
    /// <exception cref="ProfileSharingDeniedException">The troll does not share its profile with the viewer's groups.</exception>
    public async Task<TrollView?> GetAsync(int trollId, Guid viewerUserId, CancellationToken cancellationToken)
    {
        var owner = await sharedOwners.FindSharedOwnerAsync(trollId, viewerUserId, cancellationToken)
            ?? throw new ProfileSharingDeniedException();

        return await viewRepository.GetByUserIdAsync(owner.Id, cancellationToken);
    }
}
