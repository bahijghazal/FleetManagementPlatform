namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class VehicleNotAvailableException : DomainException
{
	public VehicleNotAvailableException(Guid vehicleId, string reason)
		: base("VEHICLE_NOT_AVAILABLE", $"Vehicle '{vehicleId}' is not available: {reason}")
	{
	}
	
}