using FleetManagementPlatform.Shared.Domain.ValueObjects;
using Microsoft.Extensions.Options;
using FleetService.Domain.Enums;

namespace TripService.Application.Pricing.Strategies;


public sealed class BaseRateStrategy : ICostCalculationStrategy
{
	private readonly PricingSettings _settings;

	public BaseRateStrategy(IOptions<PricingSettings> settings)
		=> _settings = settings.Value;

	public string Name => "BaseRate";

	public Money Calculate(CostCalculationContext context, Money currentSubtotal)
	{
		var ratePerKm = context.VehicleType switch
		{
			VehicleType.Sedan => _settings.SedanRatePerKm,
			VehicleType.SUV   => _settings.SuvRatePerKm,
			VehicleType.Truck => _settings.TruckRatePerKm,
			VehicleType.Van   => _settings.VanRatePerKm,
			_                 => _settings.SedanRatePerKm
		};

		var distanceCost = Math.Round(context.DistanceKm * ratePerKm, 2);
		return new Money(distanceCost, _settings.Currency);
	}
}