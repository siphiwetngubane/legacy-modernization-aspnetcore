using Arngren.BuildingBlocks.Common.Api;
using Arngren.BuildingBlocks.Common.Security;
using Arngren.Catalog.Api.Application;
using Arngren.Catalog.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arngren.Catalog.Api.Controllers;

[ApiController]
[Route("api/products")]
[Produces("application/json")]
public sealed class ProductsController : ControllerBase
{
    private readonly ProductService _products;

    public ProductsController(ProductService products) => _products = products;

    /// <summary>Paged product search. Public - the storefront reads this anonymously.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductResponse>>> Search(
        [FromQuery] string? search,
        [FromQuery] Guid? categoryId,
        [FromQuery] bool includeInactive = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _products.SearchAsync(
            search, categoryId, includeInactive,
            new PageRequest { Page = page, PageSize = pageSize }, ct);

        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(Guid id, CancellationToken ct)
        => Ok(await _products.GetByIdAsync(id, ct));

    [HttpGet("by-sku/{sku}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetBySku(string sku, CancellationToken ct)
        => Ok(await _products.GetBySkuAsync(sku, ct));

    /// <summary>Adds a product and raises ProductCreated so Inventory opens a stock record.</summary>
    [HttpPost]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Create(CreateProductRequest request, CancellationToken ct)
    {
        var product = await _products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResponse>> Update(Guid id, UpdateProductRequest request, CancellationToken ct)
        => Ok(await _products.UpdateAsync(id, request, ct));

    /// <summary>Repricing is separated from editing because it emits its own integration event.</summary>
    [HttpPatch("{id:guid}/price")]
    [Authorize(Policy = ArngrenPolicies.StaffOrAdmin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResponse>> ChangePrice(Guid id, ChangePriceRequest request, CancellationToken ct)
        => Ok(await _products.ChangePriceAsync(id, request.Price, ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = ArngrenPolicies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Discontinue(Guid id, CancellationToken ct)
    {
        await _products.DiscontinueAsync(id, ct);
        return NoContent();
    }
}
