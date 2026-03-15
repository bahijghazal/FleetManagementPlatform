using FleetManagementPlatform.Shared.Domain.Base;

namespace FleetManagementPlatform.Shared.Domain.ValueObjects;

public sealed class Location : ValueObject
{
	public double Latitude { get; }
	public double Longitude { get; }
	public string Address { get; }

	public Location(double latitude, double longitude, string address)
	{
		if (latitude < -90 || latitude > 90)
		{
			throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90.");
		}

		if (longitude < -180 || longitude > 180)
		{
			throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be between -180 and 180.");
		}

		if (string.IsNullOrWhiteSpace(address))
		{
			throw new ArgumentException("Address cannot be empty.", nameof(address));
		}
		Latitude = latitude;
		Longitude = longitude;
		Address = address;
	}
	
	// GetEqualityComponents() method from ValueObject
	protected override IEnumerable<object?> GetEqualityComponents()
	{
		yield return Latitude;
		yield return Longitude;
		yield return Address;
	}
	
	// DistanceKm method using Haversine formula
	public double DistanceTo(Location other)
	{
		if (other is null)
			throw new ArgumentNullException(nameof(other));
		
		const double R = 6371; // EARTH RADUIS
		var dLat = ToRad(other.Latitude - Latitude); // latitude differnce
		var dLon = ToRad(other.Longitude - Longitude); // longitude difference
		
		var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
		        + Math.Cos(ToRad(Latitude)) * Math.Cos(ToRad(other.Latitude)) 
		                                    * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
		var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
		return R * c;
	}

	private static double ToRad(double degrees) => degrees * Math.PI / 180;
	public override string ToString() => $"({Latitude}, {Longitude}) {Address}";

}