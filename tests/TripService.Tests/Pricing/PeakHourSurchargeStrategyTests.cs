using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetService.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using TripService.Domain.Enums;
using Xunit;

namespace TripService.Tests.Pricing;

public sealed class PeakHourSurchargeStrategyTests
{
    private static PricingSettings DefaultSettings() => new()
    {
        PeakHourMultiplier = 1.25m,
        Currency = "USD",
        PeakWindows = new List<PeakWindow>
        {
            new() { StartHour = 7,  EndHour = 9  },
            new() { StartHour = 17, EndHour = 20 }
        }
    };

    private static CostCalculationContext CtxAt(int startHour, int endHour)
        => new()
        {
            DistanceKm   = 10m,
            VehicleType  = VehicleType.Sedan,
            StartTimeUtc = new DateTime(2024, 6, 1, startHour, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, endHour,   0, 0, DateTimeKind.Utc)
        };

    [Theory]
    [InlineData(7,  8)]   // fully inside morning peak
    [InlineData(8,  10)]  // starts in peak, ends outside
    [InlineData(6,  8)]   // starts outside, ends in peak
    [InlineData(17, 19)]  // inside evening peak
    [InlineData(18, 21)]  // starts in peak, ends outside
    public void Surcharge_Applied_WhenTripOverlapsPeakWindow(int startHour, int endHour)
    {
        var strategy = new PeakHourSurchargeStrategy(Options.Create(DefaultSettings()));
        var subtotal = new Money(10.00m, "USD");

        var result = strategy.Calculate(CtxAt(startHour, endHour), subtotal);

        // 25% surcharge on $10 = $2.50
        result.Amount.Should().Be(2.50m);
    }

    [Theory]
    [InlineData(10, 11)]  // midday — outside all windows
    [InlineData(22, 23)]  // late night
    [InlineData(0,  6)]   // early morning
    public void Surcharge_NotApplied_WhenTripOutsidePeakWindows(int startHour, int endHour)
    {
        var strategy = new PeakHourSurchargeStrategy(Options.Create(DefaultSettings()));
        var subtotal = new Money(10.00m, "USD");

        var result = strategy.Calculate(CtxAt(startHour, endHour), subtotal);

        result.Amount.Should().Be(0m);
    }

    [Fact]
    public void Surcharge_IsZero_WhenMultiplierIsOne()
    {
        var settings = DefaultSettings();
        settings.PeakHourMultiplier = 1.00m; // effectively disabled
        var strategy = new PeakHourSurchargeStrategy(Options.Create(settings));

        var result = strategy.Calculate(CtxAt(8, 9), new Money(10.00m, "USD"));

        result.Amount.Should().Be(0m);
    }
}