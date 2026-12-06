using TrollIt.Application.ScriptCalls.Ports;
using TrollIt.Domain.ScriptCalls;

namespace TrollIt.Application.ScriptCalls.UseCases;

public sealed class UpdateScriptCallLimitsUseCase(ITrollScriptCallCounter scriptCallCounter)
{
    public async Task<TrollScriptCallUsage> ExecuteAsync(
        string trollNumber,
        TrollScriptCallLimits limits,
        CancellationToken cancellationToken)
    {
        await scriptCallCounter.SetLimitsAsync(trollNumber, limits, cancellationToken);
        return await scriptCallCounter.GetUsageAsync(trollNumber, cancellationToken);
    }
}
