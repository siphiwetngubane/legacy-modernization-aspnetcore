namespace Arngren.BuildingBlocks.Messaging;

public sealed class EventBusOptions
{
    public const string SectionName = "EventBus";

    /// <summary>"RabbitMQ" (default) or "InMemory" for a broker-less local run.</summary>
    public string Provider { get; set; } = "RabbitMQ";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string VirtualHost { get; set; } = "/";
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    /// <summary>Topic exchange every service publishes to.</summary>
    public string Exchange { get; set; } = "arngren.events";

    /// <summary>Durable queue owned by this service (competing-consumer pattern).</summary>
    public string QueueName { get; set; } = "arngren.default";

    public string ClientName { get; set; } = "arngren-service";
    public ushort PrefetchCount { get; set; } = 10;
    public int RetryDelaySeconds { get; set; } = 10;

    public TimeSpan RetryDelay => TimeSpan.FromSeconds(RetryDelaySeconds <= 0 ? 10 : RetryDelaySeconds);
}
