namespace Arngren.Inventory.Api.Domain;

/// <summary>Append-only audit trail. Every quantity change in the system leaves a row here.</summary>
public class StockMovement
{
    private StockMovement() { }

    public StockMovement(Guid stockItemId, int quantityDelta, string reason, string? reference)
    {
        Id = Guid.NewGuid();
        StockItemId = stockItemId;
        QuantityDelta = quantityDelta;
        Reason = reason;
        Reference = reference;
        OccurredAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid StockItemId { get; private set; }
    public int QuantityDelta { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? Reference { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }
}
