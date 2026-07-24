using System.Text.Json;
using Arngren.BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;

namespace Arngren.BuildingBlocks.Messaging.InMemory;

/// <summary>
/// Broker-less fallback: writes the event to the log instead of the wire.
/// Lets the whole solution boot on a machine with no RabbitMQ available.
/// </summary>
public sealed class LoggingEventBus : IEventBus
{
    private readonly ILogger<LoggingEventBus> _logger;

    public LoggingEventBus(ILogger<LoggingEventBus> logger) => _logger = logger;

    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent
    {
        _logger.LogInformation("[InMemory bus] {EventName} {Payload}",
            integrationEvent.EventName,
            JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), MessagingJson.Options));

        return Task.CompletedTask;
    }
}
