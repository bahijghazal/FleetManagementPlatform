using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetService.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using TripService.Domain.Enums;
using Xunit;

namespace TripService.Tests.Pricing;

public sealed class MinimumFareStrategyTests
{
	private static CostCalculationContext AnyCtx()
		=> new()
		{
			DistanceKm   = 1m,
			VehicleType  = VehicleType.Sedan,
			StartTimeUtc = new DateTime(2024, 6, 1, 10, 0, 0, DateTimeKind.Utc),
			EndTimeUtc   = new DateTime(2024, 6, 1, 11, 0, 0, DateTimeKind.Utc)
		};

	[Fact]
	public void MinimumFare_WhenSubtotalBelowMinimum_TopsUp()
	{
		var settings = Options.Create(new PricingSettings { MinimumFare = 5.00m });
		var strategy = new MinimumFareStrategy(settings);

		// Subtotal is $1.20 (below $5 minimum)
		var subtotal = new Money(1.20m, "USD");
		var result   = strategy.Calculate(AnyCtx(), subtotal);

		result.Amount.Should().Be(3.80m); // 5.00 - 1.20
	}

	[Fact]
	public void MinimumFare_WhenSubtotalMeetsMinimum_AddsNothing()
	{
		var settings = Options.Create(new PricingSettings { MinimumFare = 5.00m });
		var strategy = new MinimumFareStrategy(settings);

		var subtotal = new Money(5.00m, "USD");
		var result   = strategy.Calculate(AnyCtx(), subtotal);

		result.Amount.Should().Be(0m);
	}

	[Fact]
	public void MinimumFare_WhenSubtotalExceedsMinimum_AddsNothing()
	{
		var settings = Options.Create(new PricingSettings { MinimumFare = 5.00m });
		var strategy = new MinimumFareStrategy(settings);

		var subtotal = new Money(12.50m, "USD");
		var result   = strategy.Calculate(AnyCtx(), subtotal);

		result.Amount.Should().Be(0m);
	}
}