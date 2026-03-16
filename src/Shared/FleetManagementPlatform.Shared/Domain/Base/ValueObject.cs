using System.Collections.Generic;
using System.Linq;

namespace FleetManagementPlatform.Shared.Domain.Base;

public abstract class ValueObject // For objects that are defined by their values/properties.
{
	// Method for override to determine which fields used to determin equality
	protected abstract IEnumerable<object?> GetEqualityComponents();

	public override bool Equals(object? obj)
	{
		if(obj is null || obj.GetType() != GetType()) return false;
		// return a bool of the comparison between two fields(Equality Components)
		return GetEqualityComponents().SequenceEqual(((ValueObject)obj).GetEqualityComponents());
	}
	
	public override int GetHashCode()
		=> GetEqualityComponents().Select(x => x?.GetHashCode() ?? 0) // Get hash for all the equality components
			.Aggregate((x, y) => x ^ y); // Xoring the hashes
	
	public static bool operator==(ValueObject? left, ValueObject? right)
		=> left?.Equals(right) ?? right is null; // Equality Operator

	public static bool operator !=(ValueObject? left, ValueObject? right)
		=> !(left == right); // Inequality operator


}