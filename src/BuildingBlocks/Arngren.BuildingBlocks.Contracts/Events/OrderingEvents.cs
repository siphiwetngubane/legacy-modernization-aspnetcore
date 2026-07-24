namespace Arngren.BuildingBlocks.Contracts.Events;

public sealed record OrderLineDto(
    Guid ProductId,
    string Sku,
    int Quantity,
    decimal UnitPrice);

public sealed record OrderPlacedIntegrationEvent(
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    IReadOnlyList<OrderLineDto> Lines) : IntegrationEvent;

public sealed record OrderCancelledIntegrationEvent(
    Guid OrderId,
    IReadOnlyList<OrderLineDto> Lines) : IntegrationEvent;
