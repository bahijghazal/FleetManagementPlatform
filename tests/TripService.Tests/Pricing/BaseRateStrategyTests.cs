// tests/TripService.Tests/Pricing/BaseRateStrategyTests.cs
using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetService.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using TripService.Domain.Enums;
using Xunit;

namespace TripService.Tests.Pricing;

public sealed class BaseRateStrategyTests
{
    private static IOptions<PricingSettings> Opts(Action<PricingSettings>? configure = null)
    {
        var s = new PricingSettings();
        configure?.Invoke(s);
        return Options.Create(s);
    }

    private static CostCalculationContext Ctx(decimal km, VehicleType type)
        => new()
        {
            DistanceKm   = km,
            VehicleType  = type,
            StartTimeUtc = new DateTime(2024, 6, 1, 10, 0, 0, DateTimeKind.Utc),
            EndTimeUtc   = new DateTime(2024, 6, 1, 11, 0, 0, DateTimeKind.Utc)
        };

    [Theory]
    [InlineData(VehicleType.Sedan, 1.20)]
    [InlineData(VehicleType.SUV,   1.50)]
    [InlineData(VehicleType.Truck, 2.00)]
    [InlineData(VehicleType.Van,   1.80)]
    public void BaseRate_Applies_CorrectRatePerType(VehicleType type, decimal ratePerKm)
    {
        var strategy = new BaseRateStrategy(Opts());
        var zero     = new Money(0m, "USD");

        var result = strategy.Calculate(Ctx(10m, type), zero);

        result.Amount.Should().Be(Math.Round(10m * ratePerKm, 2));
        result.Currency.Should().Be("USD");
    }

    [Fact]
    public void BaseRate_ZeroDistance_ReturnsZero()
    {
        var strategy = new BaseRateStrategy(Opts());
        var result   = strategy.Calculate(Ctx(0m, VehicleType.Sedan), new Money(0m, "USD"));
        result.Amount.Should().Be(0m);
    }

    [Fact]
    public void BaseRate_UsesConfiguredRate_WhenOverridden()
    {
        var strategy = new BaseRateStrategy(Opts(s => s.SedanRatePerKm = 2.00m));
        var result   = strategy.Calculate(Ctx(5m, VehicleType.Sedan), new Money(0m, "USD"));
        result.Amount.Should().Be(10.00m);
    }
}