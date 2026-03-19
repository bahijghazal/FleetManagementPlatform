namespace TripService.Application.Interfaces;

public interface IEventPublisher
{
	Task PublishAsync<T>(T message, string routingKey, CancellationToken ct = default) where T : class;
}