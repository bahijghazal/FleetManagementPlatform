using FleetService.Domain.Entities;
using FleetService.Domain.Enums;

namespace FleetService.Domain.Repositories;
public interface IDriverRepository
{
	Task<Driver?> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<Driver?> GetByLicenseNumberAsync(string licenseNumber, CancellationToken ct = default);
	Task<IEnumerable<Driver>> GetAllAsync(CancellationToken ct = default);
	Task<IEnumerable<Driver>> GetByStatusAsync(DriverStatus status, CancellationToken ct = default);
	Task AddAsync(Driver driver, CancellationToken ct = default);
	void Update(Driver driver);
	void Delete(Driver driver);
}