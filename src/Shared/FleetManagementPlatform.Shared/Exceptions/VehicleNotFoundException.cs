namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class VehicleNotFoundException : DomainException
{
	public VehicleNotFoundException(Guid vehicleId)
	:base("VEHICLE_NOT_FOUND", $"Vehicle with ID '{vehicleId}' was not found.}")
	{
	}
}