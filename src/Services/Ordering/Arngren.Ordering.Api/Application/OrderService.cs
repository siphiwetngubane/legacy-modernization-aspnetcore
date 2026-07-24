using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.BuildingBlocks.Contracts.Events;
using Arngren.BuildingBlocks.Messaging;
using Arngren.Ordering.Api.Contracts;
using Arngren.Ordering.Api.Domain;
using Arngren.Ordering.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Arngren.Ordering.Api.Application;

public sealed class OrderService
{
    private readonly OrderingDbContext _db;
    private readonly CatalogClient _catalog;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        OrderingDbContext db,
        CatalogClient catalog,
        IEventBus eventBus,
        ILogger<OrderService> logger)
    {
        _db = db;
        _catalog = catalog;
        _eventBus = eventBus;
        _logger = logger;
    }

    /// <summary>
    /// Step one of the choreographed saga: persist the order as AwaitingStock and
    /// publish OrderPlaced. Inventory replies with StockReserved or StockReservationFailed.
    /// </summary>
    public async Task<OrderResponse> PlaceAsync(Guid customerId, PlaceOrderRequest request, CancellationToken ct = default)
    {
        var order = new Order(customerId, request.ShippingAddress);

        foreach (var line in request.Lines)
        {
            var product = await _catalog.GetProductAsync(line.ProductId, ct);

            if (!product.IsActive)
                throw new ConflictException($"'{product.Name}' has been discontinued and cannot be ordered.");

            order.AddItem(product.Id, product.Sku, product.Name, line.Quantity, product.Price);
        }

        order.EnsureHasItems();

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);

        var lines = order.Items
            .Select(i => new OrderLineDto(i.ProductId, i.Sku, i.Quantity, i.UnitPrice))
            .ToList();

        await _eventBus.PublishAsync(
            new OrderPlacedIntegrationEvent(order.Id, order.CustomerId, order.TotalAmount, lines), ct);

        _logger.LogInformation("Order {OrderId} placed by {CustomerId} for {Total}",
            order.Id, customerId, order.TotalAmount);

        return Map(order);
    }

    public async Task<OrderResponse> GetByIdAsync(Guid id, Guid requesterId, bool isAdmin, CancellationToken ct = default)
    {
        var order = await _db.Orders.AsNoTracking().Include(o => o.Items)
                        .FirstOrDefaultAsync(o => o.Id == id, ct)
                    ?? throw NotFoundException.For("Order", id);

        // Horizontal access control: a customer may only read their own orders.
        if (!isAdmin && order.CustomerId != requesterId)
            throw NotFoundException.For("Order", id);

        return Map(order);
    }

    public async Task<PagedResult<OrderResponse>> SearchAsync(
        Guid requesterId, bool isAdmin, OrderStatus? status, PageRequest page, CancellationToken ct = default)
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();

        if (!isAdmin)
            query = query.Where(o => o.CustomerId == requesterId);

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var total = await query.CountAsync(ct);

        var entities = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);

        return PagedResult<OrderResponse>.Create(
            entities.Select(Map).ToList(), page.Page, page.PageSize, total);
    }

    public async Task<OrderResponse> CancelAsync(Guid id, Guid requesterId, bool isAdmin, string reason, CancellationToken ct = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct)
                    ?? throw NotFoundException.For("Order", id);

        if (!isAdmin && order.CustomerId != requesterId)
            throw NotFoundException.For("Order", id);

        var wasHoldingStock = order.Status is OrderStatus.AwaitingStock or OrderStatus.Confirmed;

        order.Cancel(reason);
        await _db.SaveChangesAsync(ct);

        if (wasHoldingStock)
        {
            var lines = order.Items
                .Select(i => new OrderLineDto(i.ProductId, i.Sku, i.Quantity, i.UnitPrice))
                .ToList();

            // Compensating event - Inventory releases whatever it was holding.
            await _eventBus.PublishAsync(new OrderCancelledIntegrationEvent(order.Id, lines), ct);
        }

        return Map(order);
    }

    public async Task<OrderResponse> MarkDespatchedAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct)
                    ?? throw NotFoundException.For("Order", id);

        order.MarkDespatched();
        await _db.SaveChangesAsync(ct);

        return Map(order);
    }

    /// <summary>Called by the StockReserved handler.</summary>
    public async Task ConfirmAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null)
        {
            _logger.LogWarning("StockReserved received for unknown order {OrderId}", orderId);
            return;
        }

        if (order.Status != OrderStatus.AwaitingStock)
        {
            _logger.LogInformation("Order {OrderId} is already {Status} - ignoring duplicate event.", orderId, order.Status);
            return;
        }

        order.Confirm();
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Order {OrderId} confirmed.", orderId);
    }

    /// <summary>Called by the StockReservationFailed handler.</summary>
    public async Task RejectAsync(Guid orderId, string reason, CancellationToken ct = default)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null)
        {
            _logger.LogWarning("StockReservationFailed received for unknown order {OrderId}", orderId);
            return;
        }

        if (order.Status != OrderStatus.AwaitingStock)
            return;

        order.Reject(reason);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Order {OrderId} rejected: {Reason}", orderId, reason);
    }

    private static OrderResponse Map(Order order) =>
        new(order.Id,
            order.CustomerId,
            order.ShippingAddress,
            order.Status.ToString(),
            order.StatusReason,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.ProductId, i.Sku, i.ProductName, i.Quantity, i.UnitPrice, i.LineTotal)).ToList());
}
