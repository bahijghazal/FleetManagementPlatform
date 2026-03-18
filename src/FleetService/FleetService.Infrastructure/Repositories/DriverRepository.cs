using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.Repositories;
using FleetService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FleetService.Infrastructure.Repositories;

public sealed class DriverRepository : IDriverRepository
{
    private readonly FleetDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<DriverRepository> _logger;
    private const string AllDriversCacheKey = "drivers:all";

    public DriverRepository(FleetDbContext context, IMemoryCache cache, ILogger<DriverRepository> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Driver?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Drivers.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<Driver?> GetByLicenseNumberAsync(string licenseNumber, CancellationToken ct = default)
        => await _context.Drivers.FirstOrDefaultAsync(d => d.LicenseNumber.Value == licenseNumber.ToUpperInvariant(), ct);
    // Get all drivers and save them to memory (cache)
    public async Task<IEnumerable<Driver>> GetAllAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(AllDriversCacheKey, out IEnumerable<Driver>? cached) && cached is not null)
        {
            _logger.LogDebug("Returning drivers from cache");
            return cached;
        }
        var drivers = await _context.Drivers.ToListAsync(ct);
        _cache.Set(AllDriversCacheKey, drivers, TimeSpan.FromMinutes(5));
        return drivers;
    }

    public async Task<IEnumerable<Driver>> GetByStatusAsync(DriverStatus status, CancellationToken ct = default)
        => await _context.Drivers.Where(d => d.Status == status).ToListAsync(ct);

    public async Task AddAsync(Driver driver, CancellationToken ct = default)
    {
        await _context.Drivers.AddAsync(driver, ct);
        InvalidateCache();
    }

    public void Update(Driver driver)
    {
        _context.Drivers.Update(driver);
        InvalidateCache();
    }
    public void Delete(Driver driver)
    {
        _context.Drivers.Remove(driver);
        InvalidateCache();
    }

    private void InvalidateCache() => _cache.Remove(AllDriversCacheKey);
}
