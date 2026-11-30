namespace TrollIt.Infrastructure.Mountyhall;

public interface ITrollViewService
{
    Task<TrollView> GetViewAsync(
        string trollNumber,
        string restrictedPassword,
        CancellationToken cancellationToken);
}
