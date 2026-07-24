using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.Catalog.Api.Contracts;
using Arngren.Catalog.Api.Domain;
using Arngren.Catalog.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Catalog.Api.Application;

public sealed class CategoryService
{
    private readonly CatalogDbContext _db;

    public CategoryService(CatalogDbContext db) => _db = db;

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Categories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Slug, c.Products.Count))
            .ToListAsync(ct);

    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var category = new Category(request.Name, string.Empty);

        if (await _db.Categories.AnyAsync(c => c.Slug == category.Slug, ct))
            throw new ConflictException($"A category named '{request.Name}' already exists.");

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return new CategoryResponse(category.Id, category.Name, category.Slug, 0);
    }
}
