using TrollIt.Application.Profiles;
using TrollIt.Application.ScriptCalls.Ports;
using TrollIt.Domain.ScriptCalls;

namespace TrollIt.Application.ScriptCalls.UseCases;

public sealed class GetScriptCallUsageUseCase(
    ITrollScriptCallCounter scriptCallCounter,
    TrollProfileOwnerResolver ownerResolver)
{
    public Task<TrollScriptCallUsage> GetOwnUsageAsync(string trollNumber, CancellationToken cancellationToken) =>
        scriptCallCounter.GetUsageAsync(trollNumber, cancellationToken);

    public async Task<TrollScriptCallUsage> GetSharedUsageAsync(
        Guid viewerUserId,
        string viewerTrollNumber,
        int trollId,
        CancellationToken cancellationToken)
    {
        var owner = await ownerResolver.ResolveAsync(viewerUserId, viewerTrollNumber, trollId, cancellationToken);
        return await scriptCallCounter.GetUsageAsync(owner.TrollNumber.Value, cancellationToken);
    }
}
