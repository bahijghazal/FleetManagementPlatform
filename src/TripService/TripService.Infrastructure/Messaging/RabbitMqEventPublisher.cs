using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using TripService.Application.Interfaces;

namespace TripService.Infrastructure.Messaging;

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

		var factory = new ConnectionFactory
		{
			HostName = settings.Host,
			Port = settings.Port,
			UserName = settings.Username,
			Password = settings.Password
		};

		_connection = factory.CreateConnection();
		_channel = _connection.CreateModel();
		_channel.ExchangeDeclare(_exchangeName, ExchangeType.Topic, durable: true);
	}

	
	// Serialize message sent
	public Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default) where T : class
	{
		var json = JsonSerializer.Serialize(message);
		var body = Encoding.UTF8.GetBytes(json); // Encode message into bytes so it can be transmitted with RabbitMQ

		var props = _channel.CreateBasicProperties(); // Create the properties of the envelop that is sent
		props.Persistent = true;
		props.ContentType = "application/json"; // Tells how to deserialize
		props.MessageId = Guid.NewGuid().ToString(); // Give unique id to each message

		_channel.BasicPublish( // Send/push the message to the broker
			exchange: _exchangeName,
			routingKey: routingKey,
			basicProperties: props,
			body: body);

		_logger.LogInformation("Published event '{RoutingKey}'", routingKey);
		return Task.CompletedTask;
	}

	// Close channel and then connetion.
	public void Dispose()
	{
		_channel?.Close();
		_connection?.Close();
	}
}