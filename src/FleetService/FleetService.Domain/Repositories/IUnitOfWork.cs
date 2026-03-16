namespace FleetService.Domain.Repositories;

// This will help by making all repository operation as single transaction
// Wither everything saves or nothing (Enhancing DB consistency)
public interface IUnitOfWork
{
	Task<int> SaveChangesAsync(CancellationToken ct = default);
}