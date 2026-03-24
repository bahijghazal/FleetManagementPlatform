namespace TripService.Application.Pricing;

public sealed record StrategyContribution(string StrategyName, decimal Amount, string Currency);

// Full pricing result returned
public sealed record CostBreakdown(
	decimal TotalAmount,
	string Currency,
	IReadOnlyList<StrategyContribution> Contributions);