using Microsoft.Extensions.Logging;
using TrollIt.Application.Groups.Ports;
using TrollIt.Domain;

namespace TrollIt.Infrastructure.Groups;

public sealed partial class LoggingDomainEventDispatcher(ILogger<LoggingDomainEventDispatcher> logger)
    : IDomainEventDispatcher
{
    public Task DispatchAsync(IReadOnlyList<IDomainEvent> events, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in events)
        {
            LogDomainEvent(logger, domainEvent.GetType().Name, domainEvent.AggregateId);
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Domain event {EventName} raised for aggregate {AggregateId}")]
    private static partial void LogDomainEvent(ILogger logger, string eventName, Guid aggregateId);
}
