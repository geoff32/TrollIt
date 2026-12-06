using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.Ports;

/// <summary>Transactional access to hunting group aggregates, available inside <see cref="ITrollHuntingGroupRepository.ExecuteInTransactionAsync"/>.</summary>
public interface IHuntingGroupWriter
{
    /// <exception cref="GroupNotFoundException">The hunting group does not exist.</exception>
    Task<HuntingGroup> RequireAsync(Guid huntingGroupId, CancellationToken cancellationToken);

    Task<GroupMembershipSnapshot> LoadMembershipsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> trollUserIds,
        CancellationToken cancellationToken);

    Task AddAsync(HuntingGroup group, CancellationToken cancellationToken);

    Task SaveAsync(HuntingGroup group, CancellationToken cancellationToken);

    Task RemoveAsync(HuntingGroup group, CancellationToken cancellationToken);
}
