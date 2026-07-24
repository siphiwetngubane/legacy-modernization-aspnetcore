using Arngren.BuildingBlocks.Common.Exceptions;

namespace Arngren.Ordering.Api.Domain;

public class OrderItem
{
    private OrderItem() { }

    public OrderItem(Guid orderId, Guid productId, string sku, string productName, int quantity, decimal unitPrice)
    {
        if (quantity <= 0)
            throw new DomainException("Quantity must be at least one.");
        if (unitPrice <= 0m)
            throw new DomainException("Unit price must be greater than zero.");

        Id = Guid.NewGuid();
        OrderId = orderId;
        ProductId = productId;
        Sku = sku.Trim().ToUpperInvariant();
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = decimal.Round(unitPrice, 2);
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    public decimal LineTotal => decimal.Round(UnitPrice * Quantity, 2);
}
