namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class DriverNotAvailableException : DomainException
{
	public DriverNotAvailableException(Guid driverId, string reason)
		: base("DRIVER_NOT_AVAILABLE", $"Driver '{driverId}' is not available: {reason}")
	{
	}
}