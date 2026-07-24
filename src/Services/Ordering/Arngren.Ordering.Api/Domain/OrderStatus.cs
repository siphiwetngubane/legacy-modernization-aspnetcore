namespace Arngren.Ordering.Api.Domain;

public enum OrderStatus
{
    /// <summary>Accepted by Ordering, waiting for Inventory to confirm the reservation.</summary>
    AwaitingStock = 0,
    Confirmed = 1,
    Rejected = 2,
    Cancelled = 3,
    Despatched = 4
}
