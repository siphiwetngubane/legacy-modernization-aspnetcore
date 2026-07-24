using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Arngren.BuildingBlocks.Messaging.RabbitMq;

/// <summary>
/// Background consumer. Declares this service's durable queue, binds every subscribed
/// event type to it, and dispatches deliveries to the registered handler inside a
/// dedicated DI scope. Reconnects on its own if the broker restarts.
/// </summary>
public sealed class RabbitMqSubscriberService : BackgroundService
{
    private readonly RabbitMqConnectionProvider _connections;
    private readonly SubscriptionRegistry _registry;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly EventBusOptions _options;
    private readonly ILogger<RabbitMqSubscriberService> _logger;

    private IChannel? _channel;

    public RabbitMqSubscriberService(
        RabbitMqConnectionProvider connections,
        SubscriptionRegistry registry,
        IServiceScopeFactory scopeFactory,
        IOptions<EventBusOptions> options,
        ILogger<RabbitMqSubscriberService> logger)
    {
        _connections = connections;
        _registry = registry;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_registry.IsEmpty)
        {
            _logger.LogInformation("No integration event subscriptions registered - consumer not started.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connection = await _connections.TryGetConnectionAsync(stoppingToken).ConfigureAwait(false);
                if (connection is null)
                {
                    await Task.Delay(_options.RetryDelay, stoppingToken).ConfigureAwait(false);
                    continue;
                }

                _channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken).ConfigureAwait(false);

                await _channel.ExchangeDeclareAsync(
                    exchange: _options.Exchange,
                    type: ExchangeType.Topic,
                    durable: true,
                    autoDelete: false,
                    cancellationToken: stoppingToken).ConfigureAwait(false);

                await _channel.QueueDeclareAsync(
                    queue: _options.QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    cancellationToken: stoppingToken).ConfigureAwait(false);

                foreach (var eventName in _registry.EventNames)
                {
                    await _channel.QueueBindAsync(
                        queue: _options.QueueName,
                        exchange: _options.Exchange,
                        routingKey: eventName,
                        cancellationToken: stoppingToken).ConfigureAwait(false);

                    _logger.LogInformation("Bound {Queue} to {Exchange}/{EventName}",
                        _options.QueueName, _options.Exchange, eventName);
                }

                await _channel.BasicQosAsync(0, _options.PrefetchCount, false, stoppingToken).ConfigureAwait(false);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.ReceivedAsync += OnMessageReceivedAsync;

                await _channel.BasicConsumeAsync(
                    queue: _options.QueueName,
                    autoAck: false,
                    consumerTag: string.Empty,
                    noLocal: false,
                    exclusive: false,
                    arguments: null,
                    consumer: consumer,
                    cancellationToken: stoppingToken).ConfigureAwait(false);

                _logger.LogInformation("Consuming {Queue}", _options.QueueName);

                while (!stoppingToken.IsCancellationRequested && _channel.IsOpen)
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Consumer loop failed - retrying in {Delay}s", _options.RetryDelaySeconds);
                try
                {
                    await Task.Delay(_options.RetryDelay, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs args)
    {
        if (_channel is null)
            return;

        var eventName = string.IsNullOrWhiteSpace(args.BasicProperties.Type)
            ? args.RoutingKey
            : args.BasicProperties.Type!;

        if (!_registry.TryGet(eventName, out var subscription))
        {
            _logger.LogDebug("No handler for {EventName} - acknowledging and dropping.", eventName);
            await _channel.BasicAckAsync(args.DeliveryTag, false).ConfigureAwait(false);
            return;
        }

        try
        {
            var json = Encoding.UTF8.GetString(args.Body.Span);
            var message = JsonSerializer.Deserialize(json, subscription.EventType, MessagingJson.Options);

            if (message is null)
                throw new InvalidOperationException($"Could not deserialise payload for {eventName}.");

            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService(subscription.HandlerType);

            var handlerInterface = typeof(IIntegrationEventHandler<>).MakeGenericType(subscription.EventType);
            var method = handlerInterface.GetMethod("HandleAsync")
                         ?? throw new InvalidOperationException($"HandleAsync not found on {handlerInterface.Name}.");

            var task = (Task?)method.Invoke(handler, new object?[] { message, CancellationToken.None });
            if (task is not null)
                await task.ConfigureAwait(false);

            await _channel.BasicAckAsync(args.DeliveryTag, false).ConfigureAwait(false);
            _logger.LogInformation("Handled {EventName} via {Handler}", eventName, subscription.HandlerType.Name);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Handler failed for {EventName} - message dead-lettered.", eventName);

            // requeue:false keeps a poison message from spinning the consumer.
            await _channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false).ConfigureAwait(false);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is not null)
        {
            try
            {
                await _channel.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                // Ignore failures during shutdown.
            }

            _channel = null;
        }

        await base.StopAsync(cancellationToken).ConfigureAwait(false);
    }
}
