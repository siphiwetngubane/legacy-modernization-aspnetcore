using System.Net;
using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.Ordering.Api.Contracts;

namespace Arngren.Ordering.Api.Application;

/// <summary>
/// Synchronous read against Catalog. Pricing must be authoritative at the moment the
/// order is taken, so this one call is deliberately request/response rather than an event.
/// </summary>
public sealed class CatalogClient
{
    private readonly HttpClient _http;
    private readonly ILogger<CatalogClient> _logger;

    public CatalogClient(HttpClient http, ILogger<CatalogClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<CatalogProductDto> GetProductAsync(Guid productId, CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync($"api/products/{productId}", ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
                throw NotFoundException.For("Product", productId);

            response.EnsureSuccessStatusCode();

            var product = await response.Content.ReadFromJsonAsync<CatalogProductDto>(cancellationToken: ct);

            return product ?? throw new ConflictException($"Catalog returned an empty response for product {productId}.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Catalog service is unreachable.");
            throw new ConflictException("The catalog service is currently unavailable. Please try again shortly.");
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogError(ex, "Catalog service timed out.");
            throw new ConflictException("The catalog service did not respond in time.");
        }
    }
}
