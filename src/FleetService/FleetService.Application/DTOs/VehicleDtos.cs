using FleetService.Domain.Enums;
	
namespace FleetService.Application.DTOs;

// Vehicle Creation DTO
public sealed record CreateVehicleRequest(
	string PlateNumber,
	string Model,
	int Year,
	VehicleType Type);

// Vehicle Update DTO
public sealed record UpdateVehicleRequest(
	string Model,
	int Year,
	VehicleType Type);

// Vehicle Status Transition DTO
public sealed record TransitionVehicleStatusRequest(
	VehicleStatus NewStatus);

// Assign Driver DTO
public sealed record AssignDriverRequest(
	Guid DriverId);

// Vehicle response DTO
public sealed record VehicleResponse(
	Guid Id,
	string PlateNumber,
	string Model,
	int Year,
	VehicleType Type,
	VehicleStatus Status,
	decimal Mileage,
	Guid? DriverId);