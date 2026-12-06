using TrollIt.Application.Groups.Ports;
using TrollIt.Domain.Groups;

namespace TrollIt.Application.Groups.UseCases;

public sealed class CreateTrollGroupUseCase(ITrollGroupRepository groups)
{
    /// <exception cref="TrollIt.Domain.Groups.InvalidGroupNameException">The group name is invalid.</exception>
    public Task<TrollGroupSummary> CreateAsync(Guid userId, string name, CancellationToken cancellationToken) =>
        groups.CreateAsync(userId, name, cancellationToken);
}
