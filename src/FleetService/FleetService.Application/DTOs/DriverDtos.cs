using FleetService.Domain.Enums;

namespace FleetService.Application.DTOs;

// Create driver DTO
public sealed record CreateDriverRequest(
	string FirstName,
	string LastName,
	string LicenseNumber,
	DateTime LicenseExpiry);

	// Update Driver DTO
public sealed record UpdateDriverRequest(
	string FirstName,
	string LastName,
	DateTime LicenseExpiry);

// Assign Vehicle to driver DTO
public sealed record AssignVehicleRequest(
	Guid VehicleId);

// Response DTO
public sealed record DriverResponse(
	Guid Id,
	string FirstName,
	string LastName,
	string LicenseNumber,
	DateTime LicenseExpiry,
	DriverStatus Status,
	Guid? VehicleId,
	bool IsLicenseValid);