using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Arngren.BuildingBlocks.Messaging.RabbitMq;

/// <summary>
/// Owns the single long-lived AMQP connection for the process and hands it out lazily.
/// If the broker is down the caller gets null rather than an exception, so an unavailable
/// broker degrades the service instead of taking it offline.
/// </summary>
public sealed class RabbitMqConnectionProvider : IAsyncDisposable
{
    private readonly EventBusOptions _options;
    private readonly ILogger<RabbitMqConnectionProvider> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private IConnection? _connection;
    private DateTime _lastFailureUtc = DateTime.MinValue;

    public RabbitMqConnectionProvider(IOptions<EventBusOptions> options, ILogger<RabbitMqConnectionProvider> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IConnection?> TryGetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
            return _connection;

        // Back off briefly after a failure so every publish does not pay the TCP timeout.
        if (DateTime.UtcNow - _lastFailureUtc < TimeSpan.FromSeconds(5))
            return null;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection is { IsOpen: true })
                return _connection;

            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                VirtualHost = _options.VirtualHost,
                UserName = _options.Username,
                Password = _options.Password,
                ClientProvidedName = _options.ClientName,
                AutomaticRecoveryEnabled = true,
                TopologyRecoveryEnabled = true
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port} as {Client}",
                _options.Host, _options.Port, _options.ClientName);

            return _connection;
        }
        catch (Exception ex)
        {
            _lastFailureUtc = DateTime.UtcNow;
            _logger.LogWarning("RabbitMQ unavailable at {Host}:{Port} ({Reason}). Running in degraded mode.",
                _options.Host, _options.Port, ex.Message);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            try
            {
                // Disposing closes the connection gracefully.
                await _connection.DisposeAsync().ConfigureAwait(false);
            }
            catch
            {
                // Shutting down: nothing useful to do with a close failure.
            }

            _connection = null;
        }

        _gate.Dispose();
    }
}
