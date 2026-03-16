using FleetManagementPlatform.Shared.Domain.Base;
using System.Text.RegularExpressions;

namespace FleetService.Domain.ValueObjects;

public sealed class LicenseNumber : ValueObject
{
	private static readonly Regex _pattern = new(@"^[A-Z0-9]{6,15}$", RegexOptions.Compiled);

	public string Value { get; }

	public LicenseNumber(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			throw new ArgumentException("License number cannot be empty.", nameof(value));
		}

		var normalized = value.Trim().ToUpperInvariant();
		
		if (!_pattern.IsMatch(normalized))
		{
			throw new ArgumentException(
				$"License number '{value}' is not in a valid format.",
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