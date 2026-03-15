using FleetManagementPlatform.Shared.Domain.Base;


namespace FleetManagementPlatform.Shared.Domain.ValueObjects;

public sealed class Money : ValueObject
{
	public decimal Amount { get; }
	public string Currency { get; }

	public Money(decimal amount, string currency)
	{
		if (amount < 0)
			throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
		if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
			throw new ArgumentException("Currency must be a 3-letter ISO code.", nameof(currency));

		Amount = amount;
		Currency = currency.ToUpperInvariant();
	}

	public Money Add(Money other)
	{
		if (other.Currency != Currency)
			throw new InvalidOperationException($"Cannot add {other.Currency} to {Currency}.");
		return new Money(Amount + other.Amount, Currency);
	}

	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Amount;
		yield return Currency;
	}
	public override string ToString() => $"{Amount:F2} {Currency}";
}