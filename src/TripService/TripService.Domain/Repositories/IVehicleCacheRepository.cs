using TripService.Domain.Entities;

namespace TripService.Domain.Repositories;

public interface IVehicleCacheRepository
{
	Task<VehicleCache?> GetByIdAsync(Guid vehicleId, CancellationToken ct = default);
	Task UpsertAsync(VehicleCache cache, CancellationToken ct = default);
}