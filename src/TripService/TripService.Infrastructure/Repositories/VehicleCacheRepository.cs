using Microsoft.EntityFrameworkCore;
using TripService.Domain.Entities;
using TripService.Domain.Repositories;
using TripService.Infrastructure.Persistence;

namespace TripService.Infrastructure.Repositories;

public sealed class VehicleCacheRepository : IVehicleCacheRepository
{
	private readonly TripDbContext _context;

	public VehicleCacheRepository(TripDbContext context) => _context = context;

	// Get vehicle by ID
	public async Task<VehicleCache?> GetByIdAsync(Guid vehicleId, CancellationToken ct = default)
		=> await _context.VehicleCaches.FirstOrDefaultAsync(v => v.VehicleId == vehicleId, ct);

	// Update or insert method
	public async Task UpsertAsync(VehicleCache cache, CancellationToken ct = default)
	{
		var existing = await _context.VehicleCaches.FirstOrDefaultAsync(v => v.VehicleId == cache.VehicleId, ct);
			// If Vehicle doesn't exist in cache yet add it
		if (existing is null)
			await _context.VehicleCaches.AddAsync(cache, ct);
		// If Vehicle exist update only the needed fields.
		else
		{
			existing.Status = cache.Status;
			existing.Type = cache.Type;
			existing.LastUpdated = cache.LastUpdated;
			_context.VehicleCaches.Update(existing);
		}
	}
}