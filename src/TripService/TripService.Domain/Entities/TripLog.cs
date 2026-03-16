using FleetManagementPlatform.Shared.Domain.Base;
using FleetManagementPlatform.Shared.Domain.ValueObjects;

namespace TripService.Domain.Entities;

public sealed class TripLog : Entity
{
	public Guid TripId { get; private set; }
	public Location Location { get; private set; }
	public DateTime Timestamp { get; private set; }
	public decimal? Speed { get; private set; }

	private TripLog() { Location = null!; }

	public TripLog(Guid id, Guid tripId, Location location, DateTime timestamp, decimal? speed)
	{
		Id = id;
		TripId = tripId;
		Location = location;
		Timestamp = timestamp;
		Speed = speed;
	}
}