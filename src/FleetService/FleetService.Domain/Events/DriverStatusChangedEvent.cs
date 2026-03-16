using FleetManagementPlatform.Shared.Domain.Base;
using FleetService.Domain.Enums;

namespace FleetService.Domain.Events;

public sealed class DriverStatusChangedEvent : IDomainEvent
{
	public Guid DriverId { get; }
	public DriverStatus OldStatus { get; }
	public DriverStatus NewStatus { get; }
	public DateTime OccurredOn { get; }

	public DriverStatusChangedEvent(Guid driverId, DriverStatus oldStatus, DriverStatus newStatus)
	{
		DriverId = driverId;
		OldStatus = oldStatus;
		NewStatus = newStatus;
		OccurredOn = DateTime.UtcNow;
	}
}