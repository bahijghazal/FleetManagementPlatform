namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class InvalidTripOperationException : DomainException
{
	public InvalidTripOperationException(string message)
		: base("INVALID_TRIP_OPERATION", message) { }
}