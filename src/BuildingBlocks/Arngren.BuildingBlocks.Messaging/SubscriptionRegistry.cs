using Arngren.BuildingBlocks.Contracts;

namespace Arngren.BuildingBlocks.Messaging;

public sealed record Subscription(string EventName, Type EventType, Type HandlerType);

/// <summary>
/// Maps an incoming event name (the AMQP routing key) onto the CLR type and handler
/// that should process it. Populated at start-up via <see cref="MessagingBuilder"/>.
/// </summary>
public sealed class SubscriptionRegistry
{
    private readonly Dictionary<string, Subscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);

    public bool IsEmpty => _subscriptions.Count == 0;

    public IReadOnlyCollection<string> EventNames => _subscriptions.Keys.ToArray();

    public void Add(Type eventType, Type handlerType)
    {
        if (!typeof(IntegrationEvent).IsAssignableFrom(eventType))
            throw new ArgumentException($"{eventType.Name} must derive from IntegrationEvent.", nameof(eventType));

        _subscriptions[eventType.Name] = new Subscription(eventType.Name, eventType, handlerType);
    }

    public bool TryGet(string eventName, out Subscription subscription) =>
        _subscriptions.TryGetValue(eventName, out subscription!);
}
