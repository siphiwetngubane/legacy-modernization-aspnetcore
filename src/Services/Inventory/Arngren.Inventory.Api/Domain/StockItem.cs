using Arngren.BuildingBlocks.Common.Exceptions;

namespace Arngren.Inventory.Api.Domain;

/// <summary>
/// Stock position for a single SKU. Reservations are held separately from on-hand
/// quantity so that a pending order cannot be double-sold while it is being confirmed.
/// </summary>
public class StockItem
{
    private readonly List<StockMovement> _movements = new();

    private StockItem() { }

    public StockItem(Guid productId, string sku, int initialQuantity, int reorderThreshold = 5)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU is required.");
        if (initialQuantity < 0)
            throw new DomainException("Initial quantity cannot be negative.");

        Id = Guid.NewGuid();
        ProductId = productId;
        Sku = sku.Trim().ToUpperInvariant();
        QuantityOnHand = initialQuantity;
        QuantityReserved = 0;
        ReorderThreshold = reorderThreshold < 0 ? 0 : reorderThreshold;
        UpdatedAtUtc = DateTime.UtcNow;

        if (initialQuantity > 0)
            _movements.Add(new StockMovement(Id, initialQuantity, "Opening balance", null));
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }
    public int ReorderThreshold { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<StockMovement> Movements => _movements;

    /// <summary>Quantity that may still be promised to a customer.</summary>
    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    public bool IsBelowReorderThreshold => QuantityAvailable <= ReorderThreshold;

    public bool CanReserve(int quantity) => quantity > 0 && QuantityAvailable >= quantity;

    /// <summary>Holds stock against an order. Returns false rather than throwing - a
    /// shortfall is an expected business outcome, not an exceptional one.</summary>
    public bool TryReserve(int quantity, Guid orderId, out string? failureReason)
    {
        if (quantity <= 0)
        {
            failureReason = $"Requested quantity for {Sku} must be greater than zero.";
            return false;
        }

        if (QuantityAvailable < quantity)
        {
            failureReason = $"Insufficient stock for {Sku}: requested {quantity}, available {QuantityAvailable}.";
            return false;
        }

        QuantityReserved += quantity;
        UpdatedAtUtc = DateTime.UtcNow;
        _movements.Add(new StockMovement(Id, -quantity, "Reserved for order", orderId.ToString()));

        failureReason = null;
        return true;
    }

    /// <summary>Releases a reservation when an order is cancelled or rejected.</summary>
    public void ReleaseReservation(int quantity, Guid orderId)
    {
        if (quantity <= 0)
            return;

        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
        UpdatedAtUtc = DateTime.UtcNow;
        _movements.Add(new StockMovement(Id, quantity, "Reservation released", orderId.ToString()));
    }

    /// <summary>Converts a reservation into a real outbound movement once goods ship.</summary>
    public void CommitReservation(int quantity, Guid orderId)
    {
        if (quantity <= 0 || quantity > QuantityReserved)
            throw new DomainException($"Cannot commit {quantity} units of {Sku}: only {QuantityReserved} are reserved.");

        QuantityReserved -= quantity;
        QuantityOnHand -= quantity;
        UpdatedAtUtc = DateTime.UtcNow;
        _movements.Add(new StockMovement(Id, -quantity, "Despatched", orderId.ToString()));
    }

    public void Adjust(int delta, string reason, string? reference = null)
    {
        if (delta == 0)
            throw new DomainException("Adjustment must be non-zero.");

        if (QuantityOnHand + delta < QuantityReserved)
            throw new DomainException($"Adjustment would drop {Sku} below its reserved quantity of {QuantityReserved}.");

        QuantityOnHand += delta;
        UpdatedAtUtc = DateTime.UtcNow;
        _movements.Add(new StockMovement(Id, delta, reason, reference));
    }

    public void SetReorderThreshold(int threshold)
    {
        if (threshold < 0)
            throw new DomainException("Reorder threshold cannot be negative.");

        ReorderThreshold = threshold;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
