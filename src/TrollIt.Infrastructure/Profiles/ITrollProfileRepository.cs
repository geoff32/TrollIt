namespace TrollIt.Infrastructure.Profiles;

public interface ITrollProfileRepository
{
    Task<TrollProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);
}
