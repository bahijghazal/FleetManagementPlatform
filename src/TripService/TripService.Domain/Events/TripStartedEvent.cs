using FleetManagementPlatform.Shared.Domain.Base;

namespace TripService.Domain.Events;

public sealed class TripStartedEvent : IDomainEvent
{
	public Guid TripId { get; }
	public Guid VehicleId { get; }
	public Guid DriverId { get; }
	public DateTime OccurredOn { get; }

	public TripStartedEvent(Guid tripId, Guid vehicleId, Guid driverId)
	{
		TripId = tripId;
		VehicleId = vehicleId;
		DriverId = driverId;
		OccurredOn = DateTime.UtcNow;
	}
}