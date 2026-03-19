using Microsoft.AspNetCore.SignalR;
using TripService.Application.Interfaces;

namespace TripService.Infrastructure.Hubs;

public sealed class TripTrackingNotifier : ITripTrackingNotifier
{
	private readonly IHubContext<TripTrackingHub> _hubContext;

	public TripTrackingNotifier(IHubContext<TripTrackingHub> hubContext) => _hubContext = hubContext;

	// Send location updates for clients groups
	public Task BroadcastLocationUpdateAsync(
		Guid tripId,
		double latitude,
		double longitude,
		string address,
		decimal? speed,
		DateTime timestamp,
		CancellationToken ct = default)
	{
		return _hubContext.Clients
			.Group($"trip_{tripId}")
			.SendAsync("LocationUpdate", new
			{
				tripId,
				latitude,
				longitude,
				address,
				speed,
				timestamp
			}, ct);
	}
}