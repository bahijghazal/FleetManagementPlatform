namespace TripService.Domain.Entities;

public sealed class VehicleCache
{
	public Guid VehicleId { get; set; }
	public string Status { get; set; } = string.Empty;
	public string Type { get; set; } = string.Empty;
	public DateTime LastUpdated { get; set; }
}