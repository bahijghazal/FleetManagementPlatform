using System.Text;
using System.Text.Json;
using FleetService.Application.Interfaces;
using FleetService.Infrastructure.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace FleetService.Infrastructure.Messaging;

// We used IDisposable because cleanup is needed because it holds unmanneged resources
public sealed class RabbitMqEventPublisher : IEventPublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(IOptions<RabbitMqSettings> options, ILogger<RabbitMqEventPublisher> logger)
    {
        _logger = logger;
        var settings = options.Value;
        _exchangeName = settings.ExchangeName;

        // We use RabbitMqSetting class to make a connection with RabbitMQ broker.
        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.Username,
            Password = settings.Password
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel(); // Channel is where consuming and publishing happens
        // ExchangeType.Topic means routing keys can be used as wildcards
        // (Because we have multiple event types published)
        // Durrable is true so exchange survive event with RabbitMQ broker restarts
        _channel.ExchangeDeclare(_exchangeName, ExchangeType.Topic, durable: true);
    }

    public Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default) where T : class
    {
        var json = JsonSerializer.Serialize(message);
        // Transform message to bytes so RabbitMQ can transmit
        var body = Encoding.UTF8.GetBytes(json);

        /*
         * Configure message meta data
         */
        var props = _channel.CreateBasicProperties();
        props.Persistent = true;
        props.ContentType = "application/json";
        props.MessageId = Guid.NewGuid().ToString();
        props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        _channel.BasicPublish(
            exchange: _exchangeName,
            routingKey: routingKey,
            basicProperties: props,
            body: body);

        _logger.LogInformation("Published event '{RoutingKey}' MessageId={MessageId}", routingKey, props.MessageId);

        return Task.CompletedTask;
    }
    
    // Used for cleanup
    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}