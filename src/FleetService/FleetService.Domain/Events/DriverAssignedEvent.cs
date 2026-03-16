using FleetManagementPlatform.Shared.Domain.Base;

namespace FleetService.Domain.Events;

public sealed class DriverAssignedEvent : IDomainEvent
{
	public Guid VehicleId { get; }
	public Guid DriverId { get; }
	public DateTime OccurredOn { get; }

	public DriverAssignedEvent(Guid vehicleId, Guid driverId)
	{
		VehicleId = vehicleId;
		DriverId = driverId;
		OccurredOn = DateTime.UtcNow;
	}
}