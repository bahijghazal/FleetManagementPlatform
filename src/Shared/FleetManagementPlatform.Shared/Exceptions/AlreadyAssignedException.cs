namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class AlreadyAssignedException : DomainException
{
	public AlreadyAssignedException(string message)
		: base("ALREADY_ASSIGNED", message) { }
}