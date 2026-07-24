using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Inventory.Api.Application;

namespace Arngren.Inventory.Api.IntegrationEvents;

/// <summary>
/// Second step of the order choreography: attempt to hold stock, then tell Ordering
/// whether it succeeded. No distributed transaction, no shared database - just events.
/// </summary>
public sealed class OrderPlacedHandler : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    private readonly InventoryService _inventory;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OrderPlacedHandler> _logger;

    public OrderPlacedHandler(InventoryService inventory, IEventBus eventBus, ILogger<OrderPlacedHandler> logger)
    {
        _inventory = inventory;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPlacedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var (success, failureReason) = await _inventory.TryReserveForOrderAsync(
            integrationEvent.OrderId, integrationEvent.Lines, cancellationToken);

        if (success)
        {
            await _eventBus.PublishAsync(
                new StockReservedIntegrationEvent(integrationEvent.OrderId), cancellationToken);
        }
        else
        {
            _logger.LogWarning("Reservation failed for order {OrderId}: {Reason}",
                integrationEvent.OrderId, failureReason);

            await _eventBus.PublishAsync(
                new StockReservationFailedIntegrationEvent(
                    integrationEvent.OrderId, failureReason ?? "Stock could not be reserved."),
                cancellationToken);
        }
    }
}
