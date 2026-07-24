using System.Text.Json;
using Arngren.BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Arngren.BuildingBlocks.Messaging.RabbitMq;

/// <summary>
/// Publishes integration events onto a durable topic exchange, using the event
/// type name as the routing key. Consumers bind whichever keys they care about,
/// so adding a subscriber never requires changing the publisher.
/// </summary>
public sealed class RabbitMqEventBus : IEventBus
{
    private readonly RabbitMqConnectionProvider _connections;
    private readonly EventBusOptions _options;
    private readonly ILogger<RabbitMqEventBus> _logger;

    public RabbitMqEventBus(
        RabbitMqConnectionProvider connections,
        IOptions<EventBusOptions> options,
        ILogger<RabbitMqEventBus> logger)
    {
        _connections = connections;
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent
    {
        var routingKey = integrationEvent.GetType().Name;

        var connection = await _connections.TryGetConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (connection is null)
        {
            _logger.LogWarning("Broker unavailable - {EventName} {EventId} was not published.",
                routingKey, integrationEvent.EventId);
            return;
        }

        try
        {
            // Channels are not thread-safe, so a short-lived channel per publish is the safe default.
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            await channel.ExchangeDeclareAsync(
                exchange: _options.Exchange,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            var body = JsonSerializer.SerializeToUtf8Bytes(
                integrationEvent, integrationEvent.GetType(), MessagingJson.Options);

            var properties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                MessageId = integrationEvent.EventId.ToString(),
                Type = routingKey,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            await channel.BasicPublishAsync(
                exchange: _options.Exchange,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Published {EventName} {EventId}", routingKey, integrationEvent.EventId);
        }
        catch (Exception ex)
        {
            // A failed publish must never fail the originating HTTP request.
            // A production build would persist to a transactional outbox here.
            _logger.LogError(ex, "Failed to publish {EventName} {EventId}", routingKey, integrationEvent.EventId);
        }
    }
}
