namespace Arngren.BuildingBlocks.Contracts.Events;

public sealed record StockReservedIntegrationEvent(
    Guid OrderId) : IntegrationEvent;

public sealed record StockReservationFailedIntegrationEvent(
    Guid OrderId,
    string Reason) : IntegrationEvent;

public sealed record LowStockDetectedIntegrationEvent(
    Guid ProductId,
    string Sku,
    int QuantityAvailable,
    int ReorderThreshold) : IntegrationEvent;
