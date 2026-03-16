using FleetService.Application.DTOs;
using FleetService.Domain.Entities;

namespace FleetService.Application.Mapping;

public static class DriverMapper
{
	public static DriverResponse ToResponse(Driver driver)
		=> new(
			driver.Id,
			driver.FirstName,
			driver.LastName,
			driver.LicenseNumber.Value,
			driver.LicenseExpiry,
			driver.Status,
			driver.VehicleId,
			driver.IsLicenseValid());
}