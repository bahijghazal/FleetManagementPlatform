namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class DecommissionGuardException : DomainException
{
	public DecommissionGuardException(Guid vehicleId)
		: base("DECOMMISSION_GUARD",
			$"Vehicle '{vehicleId}' cannot be decommissioned while it has an active trip.") { }
}