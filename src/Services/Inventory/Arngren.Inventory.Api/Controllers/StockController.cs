using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Security;
using Arngren.Inventory.Api.Application;
using Arngren.Inventory.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arngren.Inventory.Api.Controllers;

[ApiController]
[Route("api/stock")]
[Produces("application/json")]
public sealed class StockController : ControllerBase
{
    private readonly InventoryService _inventory;

    public StockController(InventoryService inventory) => _inventory = inventory;

    /// <summary>Current stock positions, optionally filtered to items at or below their reorder point.</summary>
    [HttpGet]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(PagedResult<StockItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<StockItemResponse>>> Search(
        [FromQuery] string? sku,
        [FromQuery] bool onlyBelowThreshold = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await _inventory.SearchAsync(sku, onlyBelowThreshold,
            new PageRequest { Page = page, PageSize = pageSize }, ct));

    /// <summary>Availability lookup. Anonymous so the storefront can show "in stock" badges.</summary>
    [HttpGet("{sku}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(StockItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockItemResponse>> GetBySku(string sku, CancellationToken ct)
        => Ok(await _inventory.GetBySkuAsync(sku, ct));

    /// <summary>Full audit trail of movements for a SKU.</summary>
    [HttpGet("{sku}/movements")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(IReadOnlyList<StockMovementResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StockMovementResponse>>> GetMovements(string sku, CancellationToken ct)
        => Ok(await _inventory.GetMovementsAsync(sku, ct));

    /// <summary>Goods-in, shrinkage and stock-take corrections.</summary>
    [HttpPost("{sku}/adjust")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(StockItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StockItemResponse>> Adjust(string sku, AdjustStockRequest request, CancellationToken ct)
        => Ok(await _inventory.AdjustAsync(sku, request, ct));

    [HttpPut("{sku}/threshold")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(StockItemResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StockItemResponse>> SetThreshold(string sku, SetThresholdRequest request, CancellationToken ct)
        => Ok(await _inventory.SetThresholdAsync(sku, request.ReorderThreshold, ct));
}
