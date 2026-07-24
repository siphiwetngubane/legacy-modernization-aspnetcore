using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.Inventory.Api.Domain;
using Xunit;

namespace Arngren.UnitTests;

public class StockItemTests
{
    private static StockItem NewStock(int quantity = 10, int threshold = 2) =>
        new(Guid.NewGuid(), "ARN-TEST-01", quantity, threshold);

    [Fact]
    public void Available_quantity_excludes_reservations()
    {
        var stock = NewStock(10);

        Assert.True(stock.TryReserve(4, Guid.NewGuid(), out _));

        Assert.Equal(10, stock.QuantityOnHand);
        Assert.Equal(4, stock.QuantityReserved);
        Assert.Equal(6, stock.QuantityAvailable);
    }

    [Fact]
    public void Reserving_more_than_is_available_fails_without_throwing()
    {
        var stock = NewStock(3);

        var reserved = stock.TryReserve(5, Guid.NewGuid(), out var reason);

        Assert.False(reserved);
        Assert.NotNull(reason);
        Assert.Equal(0, stock.QuantityReserved);
    }

    [Fact]
    public void The_same_units_cannot_be_reserved_twice()
    {
        var stock = NewStock(5);
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        Assert.True(stock.TryReserve(5, first, out _));
        Assert.False(stock.TryReserve(1, second, out _));
    }

    [Fact]
    public void Releasing_a_reservation_returns_the_units_to_availability()
    {
        var stock = NewStock(10);
        var orderId = Guid.NewGuid();
        stock.TryReserve(6, orderId, out _);

        stock.ReleaseReservation(6, orderId);

        Assert.Equal(0, stock.QuantityReserved);
        Assert.Equal(10, stock.QuantityAvailable);
    }

    [Fact]
    public void Committing_a_reservation_reduces_the_on_hand_quantity()
    {
        var stock = NewStock(10);
        var orderId = Guid.NewGuid();
        stock.TryReserve(3, orderId, out _);

        stock.CommitReservation(3, orderId);

        Assert.Equal(7, stock.QuantityOnHand);
        Assert.Equal(0, stock.QuantityReserved);
    }

    [Fact]
    public void An_adjustment_may_not_take_stock_below_what_is_already_reserved()
    {
        var stock = NewStock(10);
        stock.TryReserve(8, Guid.NewGuid(), out _);

        Assert.Throws<DomainException>(() => stock.Adjust(-5, "Stock take"));
    }

    [Fact]
    public void Low_stock_is_flagged_against_available_rather_than_on_hand()
    {
        var stock = NewStock(quantity: 10, threshold: 5);

        Assert.False(stock.IsBelowReorderThreshold);

        stock.TryReserve(6, Guid.NewGuid(), out _);

        Assert.True(stock.IsBelowReorderThreshold);
    }

    [Fact]
    public void Every_change_is_written_to_the_movement_audit_trail()
    {
        var stock = NewStock(10);

        stock.Adjust(5, "Goods in", "PO-1001");

        Assert.Equal(2, stock.Movements.Count); // opening balance + goods in
    }
}
