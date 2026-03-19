using Microsoft.EntityFrameworkCore;
using TripService.Domain.Entities;
using TripService.Domain.Enums;
using TripService.Domain.Repositories;
using TripService.Infrastructure.Persistence;

namespace TripService.Infrastructure.Repositories;

public sealed class TripRepository : ITripRepository
{
	private readonly TripDbContext _context;

	public TripRepository(TripDbContext context) => _context = context;

	public async Task<Trip?> GetByIdAsync(Guid id, CancellationToken ct = default) => await _context.Trips.FirstOrDefaultAsync(t => t.Id == id, ct);

	public async Task<Trip?> GetByIdWithLogsAsync(Guid id, CancellationToken ct = default)
		=> await _context.Trips
			.Include(t => t.Logs)
			.FirstOrDefaultAsync(t => t.Id == id, ct);

	public async Task<IEnumerable<Trip>> GetAllAsync(CancellationToken ct = default) => await _context.Trips.ToListAsync(ct);

	public async Task<IEnumerable<Trip>> GetFilteredAsync(
		Guid? driverId, Guid? vehicleId,
		DateTime? from, DateTime? to,
		TripStatus? status,
		CancellationToken ct = default)
	{
		var query = _context.Trips.AsQueryable();

		// ====================== Filter Appending and validation ======================
		if (driverId.HasValue)
			query = query.Where(t => t.DriverId == driverId);
		if (vehicleId.HasValue)
			query = query.Where(t => t.VehicleId == vehicleId);
		if (from.HasValue)
			query = query.Where(t => t.StartTime >= from);
		if (to.HasValue)
			query = query.Where(t => t.StartTime <= to);
		if (status.HasValue)
			query = query.Where(t => t.Status == status);
		// ====================== Filter Appending and validation ======================

		return await query.OrderByDescending(t => t.StartTime).ToListAsync(ct);
	}

	public async Task AddAsync(Trip trip, CancellationToken ct = default) => await _context.Trips.AddAsync(trip, ct);

	public void Update(Trip trip) => _context.Trips.Update(trip);
}