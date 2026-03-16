using FleetService.Application.DTOs;
using FleetService.Domain.Entities;

namespace FleetService.Application.Mapping;

// To Return Vehicle Domain entity into VehicleResponse DTO
public static class VehicleMapper // Static because it only used for transformation not storing
{
	public static VehicleResponse ToResponse(Vehicle vehicle)
		=> new(
			vehicle.Id,
			vehicle.PlateNumber.Value,
			vehicle.Model,
			vehicle.Year,
			vehicle.Type,
			vehicle.Status,
			vehicle.Mileage,
			vehicle.DriverId);
}