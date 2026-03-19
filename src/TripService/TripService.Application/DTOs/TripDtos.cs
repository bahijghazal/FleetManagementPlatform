using TripService.Domain.Enums;

namespace TripService.Application.DTOs;

public sealed record LocationDto(double Latitude, double Longitude, string Address);

public sealed record CreateTripRequest(LocationDto StartLocation, LocationDto EndLocation);

public sealed record AssignTripRequest(Guid VehicleId, Guid DriverId);

public sealed record RecordLocationRequest(
	double Latitude,
	double Longitude,
	string Address,
	decimal? SpeedKmh);

public sealed record InvoiceTripRequest(decimal Amount, string Currency);

public sealed record TripLogResponse(
	Guid Id,
	Guid TripId,
	double Latitude,
	double Longitude,
	string Address,
	DateTime Timestamp,
	decimal? Speed);

public sealed record TripResponse(
	Guid Id,
	Guid? VehicleId,
	Guid? DriverId,
	LocationDto StartLocation,
	LocationDto EndLocation,
	TripStatus Status,
	DateTime? StartTime,
	DateTime? EndTime,
	decimal? DistanceKm,
	decimal? CostAmount,
	string? CostCurrency);

public sealed record TripFilterRequest(
	Guid? DriverId,
	Guid? VehicleId,
	DateTime? From,
	DateTime? To,
	TripStatus? Status);