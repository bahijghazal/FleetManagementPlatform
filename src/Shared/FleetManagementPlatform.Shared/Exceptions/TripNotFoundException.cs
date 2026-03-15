namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class TripNotFoundException : DomainException
{
	public TripNotFoundException(Guid tripId)
		: base("TRIP_NOT_FOUND", $"Trip with ID '{tripId}' was not found.")
	{
	}
	
}