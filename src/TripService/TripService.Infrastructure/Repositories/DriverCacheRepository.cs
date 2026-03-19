using Microsoft.EntityFrameworkCore;
using TripService.Domain.Entities;
using TripService.Domain.Repositories;
using TripService.Infrastructure.Persistence;

namespace TripService.Infrastructure.Repositories;

public sealed class DriverCacheRepository : IDriverCacheRepository
{
	private readonly TripDbContext _context;

	public DriverCacheRepository(TripDbContext context) => _context = context;

	public async Task<DriverCache?> GetByIdAsync(Guid driverId, CancellationToken ct = default)
		=> await _context.DriverCaches.FirstOrDefaultAsync(d => d.DriverId == driverId, ct);

	// Update or insert method 
	public async Task UpsertAsync(DriverCache cache, CancellationToken ct = default)
	{
		var existing = await _context.DriverCaches.FirstOrDefaultAsync(d => d.DriverId == cache.DriverId, ct);
		// If driver don't exist in cach yet inser
		if (existing is null)
			await _context.DriverCaches.AddAsync(cache, ct);
		// Else if driver exist only update fields
		else
		{
			existing.Status = cache.Status;
			existing.LastUpdated = cache.LastUpdated;
			_context.DriverCaches.Update(existing);
		}
	}
}