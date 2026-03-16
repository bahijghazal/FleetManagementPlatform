namespace FleetManagementPlatform.Shared.Domain.Base;

public class AggregateRoot : Entity
{ 
	public int Version { get; protected set; }
}