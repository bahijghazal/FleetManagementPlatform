namespace TripService.Application.Interfaces;

// Responsible for tracking and pushing live location updates to clients
// Will be used in SignalR, when vehicle position change 
public interface ITripTrackingNotifier
{
	// This carries all the data that will be render a live map update to subscribers
	Task BroadcastLocationUpdateAsync(
		Guid tripId,
		double latitude,
		double longitude,
		string address,
		decimal? speed,
		DateTime timestamp,
		CancellationToken ct = default);
}