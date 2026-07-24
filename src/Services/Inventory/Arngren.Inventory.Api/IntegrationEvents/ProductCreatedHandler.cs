using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Inventory.Api.Application;

namespace Arngren.Inventory.Api.IntegrationEvents;

/// <summary>
/// Catalog owns products, Inventory owns stock. Rather than Catalog calling Inventory
/// synchronously, Inventory reacts to the ProductCreated event and opens its own record.
/// </summary>
public sealed class ProductCreatedHandler : IIntegrationEventHandler<ProductCreatedIntegrationEvent>
{
    private readonly InventoryService _inventory;
    private readonly ILogger<ProductCreatedHandler> _logger;

    public ProductCreatedHandler(InventoryService inventory, ILogger<ProductCreatedHandler> logger)
    {
        _inventory = inventory;
        _logger = logger;
    }

    public async Task HandleAsync(ProductCreatedIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("ProductCreated received for {Sku}", integrationEvent.Sku);

        await _inventory.EnsureStockItemAsync(
            integrationEvent.ProductId,
            integrationEvent.Sku,
            integrationEvent.InitialStock,
            cancellationToken);
    }
}
