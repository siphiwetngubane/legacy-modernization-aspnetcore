using Arngren.BuildingBlocks.Common.Exceptions;
using Arngren.Ordering.Api.Domain;
using Xunit;

namespace Arngren.UnitTests;

public class OrderTests
{
    private static Order NewOrder() => new(Guid.NewGuid(), "Storgata 1, 0155 Oslo");

    [Fact]
    public void A_new_order_starts_awaiting_stock()
    {
        Assert.Equal(OrderStatus.AwaitingStock, NewOrder().Status);
    }

    [Fact]
    public void The_total_is_recalculated_as_lines_are_added()
    {
        var order = NewOrder();

        order.AddItem(Guid.NewGuid(), "ARN-A", "Item A", 2, 100m);
        order.AddItem(Guid.NewGuid(), "ARN-B", "Item B", 3, 49.50m);

        Assert.Equal(348.50m, order.TotalAmount);
    }

    [Fact]
    public void The_same_product_cannot_appear_on_two_lines()
    {
        var order = NewOrder();
        var productId = Guid.NewGuid();

        order.AddItem(productId, "ARN-A", "Item A", 1, 100m);

        Assert.Throws<DomainException>(() => order.AddItem(productId, "ARN-A", "Item A", 1, 100m));
    }

    [Fact]
    public void An_empty_order_is_refused()
    {
        Assert.Throws<DomainException>(() => NewOrder().EnsureHasItems());
    }

    [Fact]
    public void Confirming_twice_is_blocked_so_duplicate_events_are_harmless()
    {
        var order = NewOrder();
        order.AddItem(Guid.NewGuid(), "ARN-A", "Item A", 1, 100m);

        order.Confirm();

        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Throws<DomainException>(() => order.Confirm());
    }

    [Fact]
    public void A_rejection_records_the_reason_inventory_supplied()
    {
        var order = NewOrder();
        order.AddItem(Guid.NewGuid(), "ARN-A", "Item A", 1, 100m);

        order.Reject("Insufficient stock for ARN-A.");

        Assert.Equal(OrderStatus.Rejected, order.Status);
        Assert.Contains("Insufficient stock", order.StatusReason);
    }

    [Fact]
    public void A_despatched_order_cannot_be_cancelled()
    {
        var order = NewOrder();
        order.AddItem(Guid.NewGuid(), "ARN-A", "Item A", 1, 100m);
        order.Confirm();
        order.MarkDespatched();

        Assert.Throws<DomainException>(() => order.Cancel("Changed my mind"));
    }

    [Fact]
    public void Only_a_confirmed_order_can_be_despatched()
    {
        var order = NewOrder();
        order.AddItem(Guid.NewGuid(), "ARN-A", "Item A", 1, 100m);

        Assert.Throws<DomainException>(() => order.MarkDespatched());
    }
}
