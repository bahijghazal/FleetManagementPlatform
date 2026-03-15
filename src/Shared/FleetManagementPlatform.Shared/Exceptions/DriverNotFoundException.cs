namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class DriverNotFoundException : DomainException
{
	public DriverNotFoundException(Guid driverId)
		: base("DRIVER_NOT_FOUND", $"Driver with ID '{driverId}' was not found.")
	{
	} 
	
}