using FleetManagementPlatform.Shared.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace TripService.Application.Pricing.Strategies;


public sealed class MinimumFareStrategy : ICostCalculationStrategy
{
	private readonly PricingSettings _settings;

	public MinimumFareStrategy(IOptions<PricingSettings> settings)
		=> _settings = settings.Value;

	public string Name => "MinimumFare";

	public Money Calculate(CostCalculationContext context, Money currentSubtotal)
	{
		// If the running total already meets or exceeds the minimum, add nothing.
		if (currentSubtotal.Amount >= _settings.MinimumFare)
			return new Money(0m, _settings.Currency);

		// Otherwise top it up to the minimum.
		var topUp = _settings.MinimumFare - currentSubtotal.Amount;
		return new Money(topUp, _settings.Currency);
	}
}