// src/TripService/TripService.Application/Pricing/TripCostCalculator.cs
using FleetManagementPlatform.Shared.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TripService.Application.Pricing;


/* Strategies are injected as an ordered IEnumerable — the registration order
in DI determines execution order:
   1. BaseRateStrategy         — establishes the per-km charge
   2. MinimumFareStrategy      — floors the total if below minimum
   3. PeakHourSurchargeStrategy — adds percentage surcharge for peak hours
*/
public sealed class TripCostCalculator
{
    private readonly IEnumerable<ICostCalculationStrategy> _strategies;
    private readonly PricingSettings _settings;
    private readonly ILogger<TripCostCalculator> _logger;

    public TripCostCalculator(
        IEnumerable<ICostCalculationStrategy> strategies,
        IOptions<PricingSettings> settings,
        ILogger<TripCostCalculator> logger)
    {
        _strategies = strategies;
        _settings   = settings.Value;
        _logger     = logger;
    }

    // Returns Total and breakdown
    public (Money Total, CostBreakdown Breakdown) Calculate(CostCalculationContext context)
    {
        var contributions = new List<StrategyContribution>();
        var subtotal = new Money(0m, _settings.Currency);

        foreach (var strategy in _strategies)
        {
            var contribution = strategy.Calculate(context, subtotal);
            contributions.Add(new StrategyContribution(
                strategy.Name, contribution.Amount, contribution.Currency));

            subtotal = subtotal.Add(contribution);

            _logger.LogDebug(
                "Pricing strategy '{Strategy}' contributed {Amount} {Currency}. Running total: {Total}",
                strategy.Name, contribution.Amount, contribution.Currency, subtotal.Amount);
        }

        _logger.LogInformation(
            "Trip cost calculated: {Total} {Currency} over {Distance}km ({Type}) | " +
            "Strategies: [{Breakdown}]",
            subtotal.Amount, subtotal.Currency,
            context.DistanceKm, context.VehicleType,
            string.Join(", ", contributions.Select(c => $"{c.StrategyName}={c.Amount}")));

        var breakdown = new CostBreakdown(subtotal.Amount, subtotal.Currency, contributions);
        return (subtotal, breakdown);
    }
}