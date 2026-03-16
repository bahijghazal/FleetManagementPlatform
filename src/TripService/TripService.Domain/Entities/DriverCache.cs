namespace TripService.Domain.Entities;

public sealed class DriverCache
{
	public Guid DriverId { get; set; }
	public string Status { get; set; } = string.Empty;
	public DateTime LastUpdated { get; set; }
}