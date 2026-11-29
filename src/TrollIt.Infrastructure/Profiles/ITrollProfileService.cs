namespace TrollIt.Infrastructure.Profiles;

public interface ITrollProfileService
{
    Task<TrollProfile> GetProfileAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);
}
