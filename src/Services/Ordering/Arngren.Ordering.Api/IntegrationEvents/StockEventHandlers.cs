using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Ordering.Api.Application;

namespace Arngren.Ordering.Api.IntegrationEvents;

/// <summary>Final step of the saga - stock is held, so the order becomes Confirmed.</summary>
public sealed class StockReservedHandler : IIntegrationEventHandler<StockReservedIntegrationEvent>
{
    private readonly OrderService _orders;

    public StockReservedHandler(OrderService orders) => _orders = orders;

    public Task HandleAsync(StockReservedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default) =>
        _orders.ConfirmAsync(integrationEvent.OrderId, cancellationToken);
}

/// <summary>Compensating path - the order is rejected with the reason Inventory gave.</summary>
public sealed class StockReservationFailedHandler : IIntegrationEventHandler<StockReservationFailedIntegrationEvent>
{
    private readonly OrderService _orders;

    public StockReservationFailedHandler(OrderService orders) => _orders = orders;

    public Task HandleAsync(StockReservationFailedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default) =>
        _orders.RejectAsync(integrationEvent.OrderId, integrationEvent.Reason, cancellationToken);
}
