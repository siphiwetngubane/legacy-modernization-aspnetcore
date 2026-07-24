using Arngren.BuildingBlocks.Common.Exceptions;

namespace Arngren.Ordering.Api.Domain;

/// <summary>
/// Order aggregate. Its lifecycle is driven by events coming back from Inventory,
/// so every transition is guarded here rather than in a controller.
/// </summary>
public class Order
{
    private readonly List<OrderItem> _items = new();

    private Order() { }

    public Order(Guid customerId, string shippingAddress)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("A customer is required.");
        if (string.IsNullOrWhiteSpace(shippingAddress))
            throw new DomainException("A shipping address is required.");

        Id = Guid.NewGuid();
        CustomerId = customerId;
        ShippingAddress = shippingAddress.Trim();
        Status = OrderStatus.AwaitingStock;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string ShippingAddress { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? StatusReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items;

    public void AddItem(Guid productId, string sku, string productName, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.AwaitingStock)
            throw new DomainException("Items can only be added while the order is still being assembled.");

        if (_items.Any(i => i.ProductId == productId))
            throw new DomainException($"Product '{sku}' is already on this order.");

        _items.Add(new OrderItem(Id, productId, sku, productName, quantity, unitPrice));
        Recalculate();
    }

    public void Confirm()
    {
        if (Status != OrderStatus.AwaitingStock)
            throw new DomainException($"An order in state '{Status}' cannot be confirmed.");

        Status = OrderStatus.Confirmed;
        StatusReason = null;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status is OrderStatus.Despatched or OrderStatus.Cancelled)
            throw new DomainException($"An order in state '{Status}' cannot be rejected.");

        Status = OrderStatus.Rejected;
        StatusReason = reason;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Despatched)
            throw new DomainException("A despatched order cannot be cancelled.");
        if (Status == OrderStatus.Cancelled)
            throw new DomainException("The order has already been cancelled.");

        Status = OrderStatus.Cancelled;
        StatusReason = reason;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkDespatched()
    {
        if (Status != OrderStatus.Confirmed)
            throw new DomainException("Only a confirmed order can be despatched.");

        Status = OrderStatus.Despatched;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void EnsureHasItems()
    {
        if (_items.Count == 0)
            throw new DomainException("An order must contain at least one line.");
    }

    private void Recalculate()
    {
        TotalAmount = decimal.Round(_items.Sum(i => i.LineTotal), 2);
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
