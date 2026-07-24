namespace Arngren.BuildingBlocks.Contracts.Events;

public sealed record ProductCreatedIntegrationEvent(
    Guid ProductId,
    string Sku,
    string Name,
    decimal Price,
    int InitialStock) : IntegrationEvent;

public sealed record ProductPriceChangedIntegrationEvent(
    Guid ProductId,
    string Sku,
    decimal OldPrice,
    decimal NewPrice) : IntegrationEvent;

public sealed record ProductDiscontinuedIntegrationEvent(
    Guid ProductId,
    string Sku) : IntegrationEvent;
