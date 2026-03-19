using TripService.Domain.Repositories;

namespace TripService.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
	private readonly TripDbContext _context;

	public UnitOfWork(TripDbContext context) => _context = context;

	public Task<int> SaveChangesAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);
}