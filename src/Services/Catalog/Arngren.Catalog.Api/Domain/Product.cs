using Arngren.BuildingBlocks.Common.Exceptions;

namespace Arngren.Catalog.Api.Domain;

/// <summary>
/// Product aggregate. All state transitions go through behaviour on the entity so
/// the same rules apply whether the change arrives from the API or a message handler.
/// </summary>
public class Product
{
    private Product() { }

    public Product(string sku, string name, string description, Guid categoryId, decimal price)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");
        if (price <= 0m)
            throw new DomainException("Price must be greater than zero.");

        Id = Guid.NewGuid();
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        CategoryId = categoryId;
        Price = decimal.Round(price, 2);
        IsActive = true;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public decimal Price { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Returns the previous price so the caller can raise a price-changed event.</summary>
    public decimal ChangePrice(decimal newPrice)
    {
        if (newPrice <= 0m)
            throw new DomainException("Price must be greater than zero.");

        var rounded = decimal.Round(newPrice, 2);
        if (rounded == Price)
            throw new DomainException("The new price is identical to the current price.");

        var previous = Price;
        Price = rounded;
        UpdatedAtUtc = DateTime.UtcNow;
        return previous;
    }

    public void UpdateDetails(string name, string description, Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Product name is required.");

        Name = name.Trim();
        Description = description?.Trim() ?? string.Empty;
        CategoryId = categoryId;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Discontinue()
    {
        if (!IsActive)
            throw new DomainException("The product has already been discontinued.");

        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void Restore()
    {
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
