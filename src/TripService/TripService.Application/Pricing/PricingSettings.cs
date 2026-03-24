namespace TripService.Application.Pricing;


public sealed class PricingSettings
{
	public const string SectionName = "Pricing";

	// Base rates per km by vehicle type
	public decimal SedanRatePerKm { get; set; } = 1.20m;
	public decimal SuvRatePerKm   { get; set; } = 1.50m;
	public decimal TruckRatePerKm { get; set; } = 2.00m;
	public decimal VanRatePerKm   { get; set; } = 1.80m;

	// Minimum charge of a trip
	public decimal MinimumFare { get; set; } = 5.00m;

	// Peak-hour surcharge multiplier (1.25 == +25%)
	public decimal PeakHourMultiplier { get; set; } = 1.25m;

	// Peak windows 
	public List<PeakWindow> PeakWindows { get; set; } = new()
	{
		new PeakWindow { StartHour = 7,  EndHour = 9  },   // morning rush
		new PeakWindow { StartHour = 17, EndHour = 20 }    // evening rush
	};

	// Currency issued on all invoices
	public string Currency { get; set; } = "USD";
}

public sealed class PeakWindow
{
	public int StartHour { get; set; }
	public int EndHour { get; set; }
	public bool Contains(int hourUtc) => hourUtc >= StartHour && hourUtc < EndHour;
}