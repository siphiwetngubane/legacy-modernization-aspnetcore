using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Inventory.Api.Contracts;
using Arngren.Inventory.Api.Domain;
using Arngren.Inventory.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Inventory.Api.Application;

public sealed class InventoryService
{
    private readonly InventoryDbContext _db;
    private readonly IEventBus _eventBus;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(InventoryDbContext db, IEventBus eventBus, ILogger<InventoryService> logger)
    {
        _db = db;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<PagedResult<StockItemResponse>> SearchAsync(
        string? sku, bool onlyBelowThreshold, PageRequest page, CancellationToken ct = default)
    {
        var query = _db.StockItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(sku))
        {
            var term = sku.Trim().ToUpperInvariant();
            query = query.Where(s => s.Sku.Contains(term));
        }

        if (onlyBelowThreshold)
            query = query.Where(s => s.QuantityOnHand - s.QuantityReserved <= s.ReorderThreshold);

        var total = await query.CountAsync(ct);

        var entities = await query
            .OrderBy(s => s.Sku)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);

        return PagedResult<StockItemResponse>.Create(
            entities.Select(Map).ToList(), page.Page, page.PageSize, total);
    }

    public async Task<StockItemResponse> GetBySkuAsync(string sku, CancellationToken ct = default)
    {
        var item = await LoadBySkuAsync(sku, tracking: false, ct)
                   ?? throw NotFoundException.For("Stock item", sku);

        return Map(item);
    }

    public async Task<IReadOnlyList<StockMovementResponse>> GetMovementsAsync(string sku, CancellationToken ct = default)
    {
        var item = await LoadBySkuAsync(sku, tracking: false, ct)
                   ?? throw NotFoundException.For("Stock item", sku);

        return await _db.StockMovements.AsNoTracking()
            .Where(m => m.StockItemId == item.Id)
            .OrderByDescending(m => m.OccurredAtUtc)
            .Take(200)
            .Select(m => new StockMovementResponse(m.Id, m.QuantityDelta, m.Reason, m.Reference, m.OccurredAtUtc))
            .ToListAsync(ct);
    }

    public async Task<StockItemResponse> AdjustAsync(string sku, AdjustStockRequest request, CancellationToken ct = default)
    {
        var item = await LoadBySkuAsync(sku, tracking: true, ct)
                   ?? throw NotFoundException.For("Stock item", sku);

        item.Adjust(request.Delta, request.Reason, request.Reference);
        await _db.SaveChangesAsync(ct);

        await RaiseLowStockIfNeededAsync(item, ct);

        return Map(item);
    }

    public async Task<StockItemResponse> SetThresholdAsync(string sku, int threshold, CancellationToken ct = default)
    {
        var item = await LoadBySkuAsync(sku, tracking: true, ct)
                   ?? throw NotFoundException.For("Stock item", sku);

        item.SetReorderThreshold(threshold);
        await _db.SaveChangesAsync(ct);

        return Map(item);
    }

    /// <summary>Idempotent: replaying ProductCreated must not create a duplicate stock record.</summary>
    public async Task EnsureStockItemAsync(Guid productId, string sku, int initialQuantity, CancellationToken ct = default)
    {
        var normalised = sku.Trim().ToUpperInvariant();

        if (await _db.StockItems.AnyAsync(s => s.ProductId == productId || s.Sku == normalised, ct))
        {
            _logger.LogInformation("Stock record for {Sku} already exists - ignoring duplicate event.", normalised);
            return;
        }

        _db.StockItems.Add(new StockItem(productId, normalised, initialQuantity));
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Opened stock record for {Sku} with {Quantity} units.", normalised, initialQuantity);
    }

    /// <summary>
    /// All-or-nothing reservation across every line of an order. If any line cannot be
    /// satisfied, nothing is held and the order is told why.
    /// </summary>
    public async Task<(bool Success, string? FailureReason)> TryReserveForOrderAsync(
        Guid orderId, IReadOnlyList<OrderLineDto> lines, CancellationToken ct = default)
    {
        var skus = lines.Select(l => l.Sku.Trim().ToUpperInvariant()).Distinct().ToList();

        var items = await _db.StockItems.Where(s => skus.Contains(s.Sku)).ToListAsync(ct);

        var missing = skus.Except(items.Select(i => i.Sku)).ToList();
        if (missing.Count > 0)
            return (false, $"No stock record exists for: {string.Join(", ", missing)}.");

        // Validate the whole basket before mutating anything.
        foreach (var line in lines)
        {
            var item = items.First(i => i.Sku == line.Sku.Trim().ToUpperInvariant());
            if (!item.CanReserve(line.Quantity))
                return (false, $"Insufficient stock for {item.Sku}: requested {line.Quantity}, available {item.QuantityAvailable}.");
        }

        foreach (var line in lines)
        {
            var item = items.First(i => i.Sku == line.Sku.Trim().ToUpperInvariant());
            if (!item.TryReserve(line.Quantity, orderId, out var reason))
                return (false, reason);
        }

        await _db.SaveChangesAsync(ct);

        foreach (var item in items)
            await RaiseLowStockIfNeededAsync(item, ct);

        _logger.LogInformation("Reserved {LineCount} lines for order {OrderId}.", lines.Count, orderId);
        return (true, null);
    }

    public async Task ReleaseForOrderAsync(Guid orderId, IReadOnlyList<OrderLineDto> lines, CancellationToken ct = default)
    {
        var skus = lines.Select(l => l.Sku.Trim().ToUpperInvariant()).Distinct().ToList();
        var items = await _db.StockItems.Where(s => skus.Contains(s.Sku)).ToListAsync(ct);

        foreach (var line in lines)
        {
            var item = items.FirstOrDefault(i => i.Sku == line.Sku.Trim().ToUpperInvariant());
            item?.ReleaseReservation(line.Quantity, orderId);
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Released reservations for order {OrderId}.", orderId);
    }

    private async Task RaiseLowStockIfNeededAsync(StockItem item, CancellationToken ct)
    {
        if (!item.IsBelowReorderThreshold)
            return;

        await _eventBus.PublishAsync(new LowStockDetectedIntegrationEvent(
            item.ProductId, item.Sku, item.QuantityAvailable, item.ReorderThreshold), ct);
    }

    private Task<StockItem?> LoadBySkuAsync(string sku, bool tracking, CancellationToken ct)
    {
        var normalised = sku.Trim().ToUpperInvariant();
        var query = tracking ? _db.StockItems : _db.StockItems.AsNoTracking();
        return query.FirstOrDefaultAsync(s => s.Sku == normalised, ct);
    }

    private static StockItemResponse Map(StockItem s) =>
        new(s.Id, s.ProductId, s.Sku, s.QuantityOnHand, s.QuantityReserved, s.QuantityAvailable,
            s.ReorderThreshold, s.IsBelowReorderThreshold, s.UpdatedAtUtc);
}
