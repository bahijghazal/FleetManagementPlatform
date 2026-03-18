using FleetService.Domain.Repositories;

namespace FleetService.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
	private readonly FleetDbContext _context;

	public UnitOfWork(FleetDbContext context) => _context = context;

	public Task<int> SaveChangesAsync(CancellationToken ct = default)
		=> _context.SaveChangesAsync(ct);
}