using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Catalog.Api.Contracts;
using Arngren.Catalog.Api.Domain;
using Arngren.Catalog.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Catalog.Api.Application;

public sealed class ProductService
{
    private readonly CatalogDbContext _db;
    private readonly IEventBus _eventBus;
    private readonly ILogger<ProductService> _logger;

    public ProductService(CatalogDbContext db, IEventBus eventBus, ILogger<ProductService> logger)
    {
        _db = db;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<PagedResult<ProductResponse>> SearchAsync(
        string? search,
        Guid? categoryId,
        bool includeInactive,
        PageRequest page,
        CancellationToken ct = default)
    {
        var query = _db.Products.AsNoTracking().Include(p => p.Category).AsQueryable();

        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => p.Name.Contains(term) || p.Sku.Contains(term) || p.Description.Contains(term));
        }

        var total = await query.CountAsync(ct);

        var entities = await query
            .OrderBy(p => p.Name)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);

        var items = entities.Select(Map).ToList();

        return PagedResult<ProductResponse>.Create(items, page.Page, page.PageSize, total);
    }

    public async Task<ProductResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _db.Products.AsNoTracking().Include(p => p.Category)
                          .FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw NotFoundException.For("Product", id);

        return Map(product);
    }

    public async Task<ProductResponse> GetBySkuAsync(string sku, CancellationToken ct = default)
    {
        var normalised = sku.Trim().ToUpperInvariant();

        var product = await _db.Products.AsNoTracking().Include(p => p.Category)
                          .FirstOrDefaultAsync(p => p.Sku == normalised, ct)
                      ?? throw NotFoundException.For("Product", sku);

        return Map(product);
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();

        if (await _db.Products.AnyAsync(p => p.Sku == sku, ct))
            throw new ConflictException($"SKU '{sku}' is already in use.");

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw NotFoundException.For("Category", request.CategoryId);

        var product = new Product(sku, request.Name, request.Description, request.CategoryId, request.Price);

        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);

        // Inventory listens for this and opens a stock record for the new SKU.
        await _eventBus.PublishAsync(new ProductCreatedIntegrationEvent(
            product.Id, product.Sku, product.Name, product.Price, request.InitialStock), ct);

        _logger.LogInformation("Created product {Sku} ({ProductId})", product.Sku, product.Id);

        return await GetByIdAsync(product.Id, ct);
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw NotFoundException.For("Product", id);

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw NotFoundException.For("Category", request.CategoryId);

        product.UpdateDetails(request.Name, request.Description, request.CategoryId);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task<ProductResponse> ChangePriceAsync(Guid id, decimal newPrice, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw NotFoundException.For("Product", id);

        var oldPrice = product.ChangePrice(newPrice);
        await _db.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductPriceChangedIntegrationEvent(
            product.Id, product.Sku, oldPrice, product.Price), ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DiscontinueAsync(Guid id, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw NotFoundException.For("Product", id);

        product.Discontinue();
        await _db.SaveChangesAsync(ct);

        await _eventBus.PublishAsync(new ProductDiscontinuedIntegrationEvent(product.Id, product.Sku), ct);
    }

    private static ProductResponse Map(Product p) =>
        new(p.Id, p.Sku, p.Name, p.Description, p.CategoryId,
            p.Category != null ? p.Category.Name : string.Empty,
            p.Price, p.IsActive, p.CreatedAtUtc, p.UpdatedAtUtc);
}
