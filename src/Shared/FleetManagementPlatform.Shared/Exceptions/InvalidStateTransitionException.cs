namespace FleetManagementPlatform.Shared.Exceptions;

public sealed class InvalidStateTransitionException : DomainException
{
	public InvalidStateTransitionException(string entityType, string fromState, string toState)
		: base("INVALID_STATE_TRANSITION",
			$"Cannot transition {entityType} from '{fromState}' to '{toState}'.") { }
}