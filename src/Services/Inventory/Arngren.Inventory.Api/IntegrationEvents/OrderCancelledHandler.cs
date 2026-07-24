using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Inventory.Api.Application;

namespace Arngren.Inventory.Api.IntegrationEvents;

/// <summary>Compensating action: a cancelled order gives its reserved stock back.</summary>
public sealed class OrderCancelledHandler : IIntegrationEventHandler<OrderCancelledIntegrationEvent>
{
    private readonly InventoryService _inventory;

    public OrderCancelledHandler(InventoryService inventory) => _inventory = inventory;

    public Task HandleAsync(OrderCancelledIntegrationEvent integrationEvent, CancellationToken cancellationToken = default) =>
        _inventory.ReleaseForOrderAsync(integrationEvent.OrderId, integrationEvent.Lines, cancellationToken);
}
