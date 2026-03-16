using FleetManagementPlatform.Shared.Domain.Base;
using System.Text.RegularExpressions;

namespace FleetService.Domain.ValueObjects;

public sealed class PlateNumber : ValueObject
{
	private static readonly Regex _pattern = new(@"^[A-Z]\d{1,6}$", RegexOptions.Compiled); // Lebanese plate format
	public string Value { get; }

	public PlateNumber(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("Plate number cannot be empty..", nameof(value));
		}
		
		var normalized = value.Trim().ToUpperInvariant(); // Normalize input to check pattern
		// Check normalized value with pattern
		if (!(_pattern.IsMatch(normalized)))
		{
			throw new ArgumentException($"Plate number '{value}' is not in a valid format (e.g., ABC-1234).",
				nameof(value));
		}
		
		Value = normalized;
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Value;
	}
	
	public override string ToString() => Value;
}