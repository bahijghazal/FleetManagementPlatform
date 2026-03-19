using TripService.Domain.Entities;
using TripService.Domain.Enums;

namespace TripService.Domain.Repositories;

public interface ITripRepository
{
	Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<Trip?> GetByIdWithLogsAsync(Guid id, CancellationToken ct = default);
	Task<IEnumerable<Trip>> GetAllAsync(CancellationToken ct = default);
	Task<IEnumerable<Trip>> GetFilteredAsync(Guid? driverId, Guid? vehicleId, DateTime? from, DateTime? to, TripStatus? status, CancellationToken ct = default);
	Task AddAsync(Trip trip, CancellationToken ct = default);
	void Update(Trip trip);
}