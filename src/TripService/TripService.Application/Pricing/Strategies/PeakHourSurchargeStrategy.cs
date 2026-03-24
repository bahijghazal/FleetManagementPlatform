using FleetManagementPlatform.Shared.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace TripService.Application.Pricing.Strategies;


public sealed class PeakHourSurchargeStrategy : ICostCalculationStrategy
{
	private readonly PricingSettings _settings;

	public PeakHourSurchargeStrategy(IOptions<PricingSettings> settings)
		=> _settings = settings.Value;

	public string Name => "PeakHourSurcharge";

	public Money Calculate(CostCalculationContext context, Money currentSubtotal)
	{
		if (!IsPeakTrip(context))
			return new Money(0m, _settings.Currency);

		// Extra amount = subtotal * (multiplier - 1)
		var surcharge = Math.Round(
			currentSubtotal.Amount * (_settings.PeakHourMultiplier - 1m), 2);

		return new Money(surcharge, _settings.Currency);
	}

	private bool IsPeakTrip(CostCalculationContext context)
	{
		var startHour = context.StartTimeUtc.Hour;
		var endHour   = context.EndTimeUtc.Hour;

		return _settings.PeakWindows.Any(w => w.Contains(startHour) || w.Contains(endHour));
	}
}