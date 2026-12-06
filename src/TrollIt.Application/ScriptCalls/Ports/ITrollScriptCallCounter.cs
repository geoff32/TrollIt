using TrollIt.Domain.ScriptCalls;

namespace TrollIt.Application.ScriptCalls.Ports;

public interface ITrollScriptCallCounter
{
    Task IncrementAsync(string trollNumber, string scriptName, CancellationToken cancellationToken);
    Task<TrollScriptCallUsage> GetUsageAsync(string trollNumber, CancellationToken cancellationToken);
    Task SetLimitsAsync(string trollNumber, TrollScriptCallLimits limits, CancellationToken cancellationToken);
}
