using FleetManagementPlatform.Shared.Domain.Base;

namespace FleetService.Domain.Events;

public sealed class DriverUnassignedEvent : IDomainEvent
{
	public Guid VehicleId { get; }
	public Guid DriverId { get; }
	public DateTime OccurredOn { get; }

	public DriverUnassignedEvent(Guid vehicleId, Guid driverId)
	{
		VehicleId = vehicleId;
		DriverId = driverId;
		OccurredOn = DateTime.UtcNow;
	}
}