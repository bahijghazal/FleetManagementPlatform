using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetService.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using TripService.Domain.Enums;
using Xunit;

namespace TripService.Tests.Pricing;

public sealed class TripCostCalculatorTests
{
    private static PricingSettings Settings() => new()
    {
        SedanRatePerKm     = 1.20m,
        SuvRatePerKm       = 1.50m,
        TruckRatePerKm     = 2.00m,
        VanRatePerKm       = 1.80m,
        MinimumFare        = 5.00m,
        PeakHourMultiplier = 1.25m,
        Currency           = "USD",
        PeakWindows = new List<PeakWindow>
        {
            new() { StartHour = 7,  EndHour = 9  },
            new() { StartHour = 17, EndHour = 20 }
        }
    };

    private TripCostCalculator BuildCalculator(PricingSettings? overrides = null)
    {
        var opts = Options.Create(overrides ?? Settings());
        var strategies = new ICostCalculationStrategy[]
        {
            new BaseRateStrategy(opts),
            new MinimumFareStrategy(opts),
            new PeakHourSurchargeStrategy(opts)
        };
        return new TripCostCalculator(strategies, opts, NullLogger<TripCostCalculator>.Instance);
    }

    [Fact]
    public void OffPeak_Sedan_10km_ShouldCharge_BaseRateOnly()
    {
        // 10km * $1.20 = $12.00  (above minimum, off-peak)
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 10m,
            VehicleType  = VehicleType.Sedan,
            StartTimeUtc = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 13, 0, 0, DateTimeKind.Utc)
        };

        var (total, breakdown) = BuildCalculator().Calculate(ctx);

        total.Amount.Should().Be(12.00m);
        breakdown.Contributions.Should().HaveCount(3);
        breakdown.Contributions[0].StrategyName.Should().Be("BaseRate");
        breakdown.Contributions[0].Amount.Should().Be(12.00m);
        breakdown.Contributions[1].StrategyName.Should().Be("MinimumFare");
        breakdown.Contributions[1].Amount.Should().Be(0m);   // already above minimum
        breakdown.Contributions[2].StrategyName.Should().Be("PeakHourSurcharge");
        breakdown.Contributions[2].Amount.Should().Be(0m);   // off-peak
    }

    [Fact]
    public void PeakHour_Truck_20km_ShouldApply_SurchargeOnTopOfBase()
    {
        // Base: 20km * $2.00 = $40.00
        // Minimum: 0 (above $5)
        // Surcharge: $40.00 * 0.25 = $10.00
        // Total: $50.00
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 20m,
            VehicleType  = VehicleType.Truck,
            StartTimeUtc = new DateTime(2024, 6, 1, 8, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 9, 0, 0, DateTimeKind.Utc)
        };

        var (total, breakdown) = BuildCalculator().Calculate(ctx);

        total.Amount.Should().Be(50.00m);
        breakdown.Contributions[2].Amount.Should().Be(10.00m);
    }

    [Fact]
    public void ShortTrip_BelowMinimumFare_ShouldTopUp()
    {
        // Base: 1km * $1.20 = $1.20
        // Minimum: $5.00 - $1.20 = $3.80 top-up
        // Surcharge: ($1.20 + $3.80) * 0 = $0 (off-peak)
        // Total: $5.00
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 1m,
            VehicleType  = VehicleType.Sedan,
            StartTimeUtc = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 12, 5, 0, DateTimeKind.Utc)
        };

        var (total, breakdown) = BuildCalculator().Calculate(ctx);

        total.Amount.Should().Be(5.00m);
        breakdown.Contributions[1].Amount.Should().Be(3.80m);
    }

    [Fact]
    public void ShortPeakTrip_MinimumFareThenSurcharge_ChainedCorrectly()
    {
        // Base: 1km * $1.20 = $1.20
        // Minimum: $3.80 top-up  → subtotal before surcharge = $5.00
        // Surcharge: $5.00 * 0.25 = $1.25
        // Total: $6.25
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 1m,
            VehicleType  = VehicleType.Sedan,
            StartTimeUtc = new DateTime(2024, 6, 1, 8, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 8, 5, 0, DateTimeKind.Utc)
        };

        var (total, breakdown) = BuildCalculator().Calculate(ctx);

        total.Amount.Should().Be(6.25m);
        breakdown.Contributions[2].Amount.Should().Be(1.25m);
    }

    [Fact]
    public void Breakdown_ContainsCorrectNumberOfContributions()
    {
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 10m,
            VehicleType  = VehicleType.Van,
            StartTimeUtc = new DateTime(2024, 6, 1, 10, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 11, 0, 0, DateTimeKind.Utc)
        };

        var (_, breakdown) = BuildCalculator().Calculate(ctx);

        // One entry per strategy, always — even when contribution is zero
        breakdown.Contributions.Should().HaveCount(3);
        breakdown.Contributions.Select(c => c.StrategyName)
            .Should().ContainInOrder("BaseRate", "MinimumFare", "PeakHourSurcharge");
    }

    [Fact]
    public void ZeroDistance_OffPeak_ShouldStillChargeMinimumFare()
    {
        var ctx = new CostCalculationContext
        {
            DistanceKm   = 0m,
            VehicleType  = VehicleType.Sedan,
            StartTimeUtc = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc)
        };

        var (total, _) = BuildCalculator().Calculate(ctx);

        total.Amount.Should().Be(5.00m);
    }
}