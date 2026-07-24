using System.ComponentModel.DataAnnotations;

namespace Arngren.Inventory.Api.Contracts;

public sealed class AdjustStockRequest
{
    [Required]
    public int Delta { get; set; }

    [Required, MaxLength(200)]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Reference { get; set; }
}

public sealed class SetThresholdRequest
{
    [Range(0, 10_000)]
    public int ReorderThreshold { get; set; }
}

public sealed record StockItemResponse(
    Guid Id,
    Guid ProductId,
    string Sku,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderThreshold,
    bool IsBelowReorderThreshold,
    DateTime UpdatedAtUtc);

public sealed record StockMovementResponse(
    Guid Id,
    int QuantityDelta,
    string Reason,
    string? Reference,
    DateTime OccurredAtUtc);
