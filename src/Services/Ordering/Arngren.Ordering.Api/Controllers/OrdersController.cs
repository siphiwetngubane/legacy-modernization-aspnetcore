using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Security;
using Arngren.Ordering.Api.Application;
using Arngren.Ordering.Api.Contracts;
using Arngren.Ordering.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arngren.Ordering.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly OrderService _orders;

    public OrdersController(OrderService orders) => _orders = orders;

    /// <summary>
    /// Places an order. Returns 202 Accepted: pricing is validated synchronously against
    /// Catalog, but stock is confirmed asynchronously by Inventory, so the order starts
    /// in AwaitingStock and settles to Confirmed or Rejected within moments.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Place(PlaceOrderRequest request, CancellationToken ct)
    {
        var order = await _orders.PlaceAsync(User.GetRequiredUserId(), request, ct);
        return AcceptedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken ct)
        => Ok(await _orders.GetByIdAsync(id, User.GetRequiredUserId(), User.IsAdmin(), ct));

    /// <summary>Customers see their own orders; administrators see everything.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OrderResponse>>> Search(
        [FromQuery] OrderStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _orders.SearchAsync(
            User.GetRequiredUserId(), User.IsAdmin(), status,
            new PageRequest { Page = page, PageSize = pageSize }, ct));

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid id, CancelOrderRequest request, CancellationToken ct)
        => Ok(await _orders.CancelAsync(id, User.GetRequiredUserId(), User.IsAdmin(), request.Reason, ct));

    [HttpPost("{id:guid}/despatch")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<OrderResponse>> Despatch(Guid id, CancellationToken ct)
        => Ok(await _orders.MarkDespatchedAsync(id, ct));
}
