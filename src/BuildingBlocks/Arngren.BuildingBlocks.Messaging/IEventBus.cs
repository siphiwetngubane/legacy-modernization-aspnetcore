using Arngren.BuildingBlocks.Contracts;

namespace Arngren.BuildingBlocks.Messaging;

/// <summary>Publish side of the event-driven backbone.</summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : IntegrationEvent;
}

/// <summary>Consume side. One handler per (service, event) pair.</summary>
public interface IIntegrationEventHandler<in TEvent> where TEvent : IntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken = default);
}
