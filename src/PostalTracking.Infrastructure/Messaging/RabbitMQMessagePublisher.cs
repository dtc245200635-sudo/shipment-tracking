using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PostalTracking.Core.Interfaces;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace PostalTracking.Infrastructure.Messaging;

public class RabbitMQMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly RabbitMQSettings _settings;
    private readonly ILogger<RabbitMQMessagePublisher> _logger;
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private bool _isInitialized;

    public RabbitMQMessagePublisher(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQMessagePublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_isInitialized && _channel is { IsOpen: true })
            return;

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            if (_isInitialized && _channel is { IsOpen: true })
                return;

            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost
            };

            _logger.LogInformation("Connecting to RabbitMQ at {Host}:{Port}...", _settings.HostName, _settings.Port);
            _connection = await factory.CreateConnectionAsync(cancellationToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await _channel.ExchangeDeclareAsync(
                exchange: _settings.ExchangeName,
                type: ExchangeType.Direct,
                durable: true,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: _settings.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: _settings.QueueName,
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                cancellationToken: cancellationToken);

            _isInitialized = true;
            _logger.LogInformation("Successfully connected to RabbitMQ and declared exchange '{Exchange}' & queue '{Queue}'",
                _settings.ExchangeName, _settings.QueueName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not connect to RabbitMQ broker at {Host}:{Port}. Will retry on next publish or use fallback.",
                _settings.HostName, _settings.Port);
            _isInitialized = false;
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task PublishAsync<T>(string queueOrTopic, T message, CancellationToken cancellationToken = default) where T : class
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("[RabbitMQ Disabled] Message of type {Type} simulated publish.", typeof(T).Name);
            return;
        }

        try
        {
            await EnsureConnectedAsync(cancellationToken);

            var routingKey = string.IsNullOrWhiteSpace(queueOrTopic) ? _settings.RoutingKey : queueOrTopic;
            var json = JsonSerializer.Serialize(message, new JsonSerializerOptions { WriteIndented = false });
            var body = Encoding.UTF8.GetBytes(json);

            var basicProperties = new BasicProperties
            {
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            await _channel!.BasicPublishAsync(
                exchange: _settings.ExchangeName,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: basicProperties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation("Published event {Type} to exchange '{Exchange}' with routing key '{RoutingKey}'",
                typeof(T).Name, _settings.ExchangeName, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message {Type} to RabbitMQ. Exception: {Message}", typeof(T).Name, ex.Message);
            // Non-blocking: Do not crash business operation if broker is momentarily unreachable
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
        {
            await _channel.CloseAsync();
            _channel.Dispose();
        }
        if (_connection != null)
        {
            await _connection.CloseAsync();
            _connection.Dispose();
        }
        _semaphore.Dispose();
    }
}
