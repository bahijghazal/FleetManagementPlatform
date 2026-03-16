using FleetService.Application.DTOs;
using FleetService.Domain.Enums;

namespace FleetService.Application.Interfaces;

public interface IDriverService
{
	Task<DriverResponse> CreateAsync(CreateDriverRequest request, CancellationToken ct = default);
	Task<DriverResponse> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<IEnumerable<DriverResponse>> GetAllAsync(DriverStatus? status, CancellationToken ct = default);
	Task<DriverResponse> UpdateAsync(Guid id, UpdateDriverRequest request, CancellationToken ct = default);
	Task DeleteAsync(Guid id, CancellationToken ct = default);
	Task<DriverResponse> AssignVehicleAsync(Guid driverId, AssignVehicleRequest request, CancellationToken ct = default);
	Task<DriverResponse> UnassignVehicleAsync(Guid driverId, CancellationToken ct = default);
}