using FleetService.Application.DTOs;
using FleetService.Domain.Enums;

namespace FleetService.Application.Interfaces;

public interface IVehicleService
{
	Task<VehicleResponse> CreateAsync(CreateVehicleRequest request, CancellationToken ct = default);
	Task<VehicleResponse> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<IEnumerable<VehicleResponse>> GetAllAsync(VehicleStatus? status, VehicleType? type, CancellationToken ct = default);
	Task<VehicleResponse> UpdateAsync(Guid id, UpdateVehicleRequest request, CancellationToken ct = default);
	Task DeleteAsync(Guid id, CancellationToken ct = default);
	Task<VehicleResponse> TransitionStatusAsync(Guid id, TransitionVehicleStatusRequest request, CancellationToken ct = default);
	Task<VehicleResponse> AssignDriverAsync(Guid vehicleId, AssignDriverRequest request, CancellationToken ct = default);
	Task<VehicleResponse> UnassignDriverAsync(Guid vehicleId, CancellationToken ct = default);
}