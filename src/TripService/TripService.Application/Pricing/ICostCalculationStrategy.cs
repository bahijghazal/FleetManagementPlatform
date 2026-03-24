using FleetManagementPlatform.Shared.Domain.ValueObjects;

namespace TripService.Application.Pricing;


public interface ICostCalculationStrategy
{

	string Name { get; }
	// context contain immutable trip data
	Money Calculate(CostCalculationContext context, Money currentSubtotal);
}