namespace FleetService.Application.Interfaces;

// Allows the application to publish domain events to meassage broker (RabbitMQ)
// and other microservices can react to them
public interface IEventPublisher
{
	// To contact rabbit mk on who to receive a messag
	// We send the event object and RabbitMQ who should receive the message using routingKey
	Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default) where T : class;
	
}