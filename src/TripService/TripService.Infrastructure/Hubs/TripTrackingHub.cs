using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace TripService.Infrastructure.Hubs;

public sealed class TripTrackingHub : Hub
{
	private readonly ILogger<TripTrackingHub> _logger;

	public TripTrackingHub(ILogger<TripTrackingHub> logger)
		=> _logger = logger;


	// This one will be for admins and dispatchers to receive updates for trips
	public async Task SubscribeToTrip(Guid tripId)
	{
		await Groups.AddToGroupAsync(Context.ConnectionId, $"trip_{tripId}");
		_logger.LogInformation("Client {ConnectionId} subscribed to Trip {TripId}", Context.ConnectionId, tripId);
	}

	public async Task UnsubscribeFromTrip(Guid tripId)
	{
		await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"trip_{tripId}");
	}

	public override Task OnConnectedAsync()
	{
		_logger.LogInformation("Client connected: {ConnectionId} User: {User}", Context.ConnectionId, Context.User?.Identity?.Name);
		return base.OnConnectedAsync();
	}

	public override Task OnDisconnectedAsync(Exception? exception)
	{
		_logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
		return base.OnDisconnectedAsync(exception);
	}
}