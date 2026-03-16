using FleetService.Domain.Entities;
using FleetService.Domain.Enums;

namespace FleetService.Domain.Repositories;
public interface IVehicleRepository
{
	Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<Vehicle?> GetByPlateNumberAsync(string plateNumber, CancellationToken ct = default);
	Task<IEnumerable<Vehicle>> GetAllAsync(CancellationToken ct = default);
	Task<IEnumerable<Vehicle>> GetByStatusAsync(VehicleStatus status, CancellationToken ct = default);
	Task<IEnumerable<Vehicle>> GetByTypeAsync(VehicleType type, CancellationToken ct = default);
	Task AddAsync(Vehicle vehicle, CancellationToken ct = default);
	void Update(Vehicle vehicle);
	void Delete(Vehicle vehicle);
}