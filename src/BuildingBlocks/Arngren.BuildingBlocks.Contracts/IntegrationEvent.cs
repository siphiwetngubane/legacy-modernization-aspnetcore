using System.Text.Json.Serialization;

namespace Arngren.BuildingBlocks.Contracts;

/// <summary>
/// Base type for every message that crosses a service boundary.
/// Integration events are the only coupling allowed between bounded contexts.
/// </summary>
public abstract record IntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();

    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;

    /// <summary>Used as the AMQP routing key and for handler dispatch.</summary>
    [JsonIgnore]
    public string EventName => GetType().Name;
}
