using FleetService.Domain.Enums;

namespace TripService.Application.Pricing;


public sealed class CostCalculationContext
{
	public decimal DistanceKm { get; init; }

	public VehicleType VehicleType { get; init; }

	public DateTime StartTimeUtc { get; init; }

	public DateTime EndTimeUtc { get; init; }
}