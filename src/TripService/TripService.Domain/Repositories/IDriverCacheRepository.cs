using TripService.Domain.Entities;

namespace TripService.Domain.Repositories;

public interface IDriverCacheRepository
{
	Task<DriverCache?> GetByIdAsync(Guid driverId, CancellationToken ct = default);
	Task UpsertAsync(DriverCache cache, CancellationToken ct = default);
}