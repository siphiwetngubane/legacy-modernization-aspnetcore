using System.ComponentModel.DataAnnotations;

namespace Arngren.Catalog.Api.Contracts;

public sealed class CreateProductRequest
{
    [Required, MaxLength(32)]
    public string Sku { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }

    [Range(0.01, 1_000_000)]
    public decimal Price { get; set; }

    [Range(0, 100_000)]
    public int InitialStock { get; set; }
}

public sealed class UpdateProductRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public Guid CategoryId { get; set; }
}

public sealed class ChangePriceRequest
{
    [Range(0.01, 1_000_000)]
    public decimal Price { get; set; }
}

public sealed class CreateCategoryRequest
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;
}

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string Description,
    Guid CategoryId,
    string CategoryName,
    decimal Price,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CategoryResponse(Guid Id, string Name, string Slug, int ProductCount);
