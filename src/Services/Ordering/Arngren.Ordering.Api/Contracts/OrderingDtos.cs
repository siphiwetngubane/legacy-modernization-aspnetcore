using System.ComponentModel.DataAnnotations;

namespace Arngren.Ordering.Api.Contracts;

public sealed class PlaceOrderRequest
{
    [Required, MaxLength(400)]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<PlaceOrderLine> Lines { get; set; } = new();
}

public sealed class PlaceOrderLine
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

public sealed class CancelOrderRequest
{
    [MaxLength(400)]
    public string Reason { get; set; } = "Cancelled by customer";
}

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string ShippingAddress,
    string Status,
    string? StatusReason,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<OrderItemResponse> Items);

public sealed record OrderItemResponse(
    Guid ProductId,
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

/// <summary>Shape returned by the Catalog service - the read model Ordering depends on.</summary>
public sealed record CatalogProductDto(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    bool IsActive);
