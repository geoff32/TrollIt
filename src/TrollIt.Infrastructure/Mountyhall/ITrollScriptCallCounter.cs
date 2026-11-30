namespace TrollIt.Infrastructure.Mountyhall;

public interface ITrollScriptCallCounter
{
    Task IncrementAsync(string trollNumber, string scriptName, CancellationToken cancellationToken);
}
