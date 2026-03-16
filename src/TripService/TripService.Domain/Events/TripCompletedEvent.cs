using FleetManagementPlatform.Shared.Domain.Base;

namespace TripService.Domain.Events;

public sealed class TripCompletedEvent : IDomainEvent
{
	public Guid TripId { get; }
	public Guid VehicleId { get; }
	public Guid DriverId { get; }
	public decimal DistanceKm { get; }
	public DateTime OccurredOn { get; }

	public TripCompletedEvent(Guid tripId, Guid vehicleId, Guid driverId, decimal distanceKm)
	{
		TripId = tripId;
		VehicleId = vehicleId;
		DriverId = driverId;
		DistanceKm = distanceKm;
		OccurredOn = DateTime.UtcNow;
	}
}