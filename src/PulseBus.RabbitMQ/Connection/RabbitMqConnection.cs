#nullable enable
using System;
using System.Net.Security;
using System.Threading;
using System.Threading.Tasks;
using RabbitMQ.Client;

namespace PulseBus.RabbitMQ.Connection;

/// <summary>Single RabbitMQ connection shared by the application (reconnects when closed).</summary>
public class RabbitMqConnection : IAsyncDisposable
{
    private readonly RabbitMqConnectionOptions _options;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    /// <summary>Creates the connection holder (it connects on first use).</summary>
    /// <param name="options">RabbitMQ settings.</param>
    public RabbitMqConnection(RabbitMqConnectionOptions options)
    {
        _options = options;
    }

    /// <summary>RabbitMQ settings.</summary>
    public RabbitMqConnectionOptions Options => _options;

    /// <summary>Returns the open connection, opening it if needed. Thread-safe.</summary>
    public async Task<IConnection> GetConnectionAsync()
    {
        if (_connection is { IsOpen: true })
            return _connection;

        // Concurrent callers must share one connection instead of each opening its own.
        await _lock.WaitAsync();
        try
        {
            if (_connection is { IsOpen: true })
                return _connection;

            if (_connection is not null)
                await _connection.DisposeAsync();

            var factory = new ConnectionFactory
            {
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.Username,
                Password = _options.Password,
                VirtualHost = string.IsNullOrWhiteSpace(_options.VirtualHost) ? "/" : _options.VirtualHost
            };

            if (_options.UseTls)
            {
                factory.Ssl.Enabled = true;
                factory.Ssl.ServerName = _options.Host;
                factory.Ssl.AcceptablePolicyErrors = SslPolicyErrors.RemoteCertificateNameMismatch |
                                                     SslPolicyErrors.RemoteCertificateChainErrors;
            }

            _connection = await factory.CreateConnectionAsync();
            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Closes the connection.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        _lock.Dispose();
    }
}
