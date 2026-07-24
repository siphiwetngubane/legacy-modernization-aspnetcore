using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.Catalog.Api.Domain;
using Xunit;

namespace Arngren.UnitTests;

public class ProductTests
{
    private static Product NewProduct(decimal price = 1000m) =>
        new("arn-test-01", "Test Product", "A product used in tests.", Guid.NewGuid(), price);

    [Fact]
    public void Constructor_normalises_the_sku_to_upper_case()
    {
        var product = NewProduct();
        Assert.Equal("ARN-TEST-01", product.Sku);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999.99)]
    public void Constructor_rejects_a_non_positive_price(decimal price)
    {
        Assert.Throws<DomainException>(() => NewProduct(price));
    }

    [Fact]
    public void ChangePrice_returns_the_previous_price_for_the_integration_event()
    {
        var product = NewProduct(1000m);

        var previous = product.ChangePrice(1250m);

        Assert.Equal(1000m, previous);
        Assert.Equal(1250m, product.Price);
    }

    [Fact]
    public void ChangePrice_rejects_a_no_op_change()
    {
        var product = NewProduct(1000m);
        Assert.Throws<DomainException>(() => product.ChangePrice(1000m));
    }

    [Fact]
    public void Discontinue_is_not_idempotent_and_guards_against_a_double_call()
    {
        var product = NewProduct();

        product.Discontinue();

        Assert.False(product.IsActive);
        Assert.Throws<DomainException>(() => product.Discontinue());
    }
}
