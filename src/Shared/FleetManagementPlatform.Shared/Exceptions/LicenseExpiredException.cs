namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class LicenseExpiredException : DomainException
{
	public LicenseExpiredException(Guid driverId)
		: base("LICENSE_EXPIRED",
			$"Driver '{driverId}' has an expired license and cannot be assigned.") { }
}