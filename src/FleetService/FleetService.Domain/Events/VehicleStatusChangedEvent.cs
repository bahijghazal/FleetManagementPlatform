using FleetManagementPlatform.Shared.Domain.Base;
using FleetService.Domain.Enums;

namespace FleetService.Domain.Events;
public sealed class VehicleStatusChangedEvent : IDomainEvent
{
	public Guid VehicleId { get; }
	public VehicleStatus OldStatus { get; }
	public VehicleStatus NewStatus { get; }
	public DateTime OccurredOn { get; }
	
	public VehicleStatusChangedEvent(Guid vehicleId, VehicleStatus oldStatus, VehicleStatus newStatus)
	{
		VehicleId = vehicleId;
		OldStatus = oldStatus;
		NewStatus = newStatus;
		OccurredOn = DateTime.UtcNow;
	}
	
}