using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.Repositories;
using FleetService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FleetService.Infrastructure.Repositories;

public sealed class VehicleRepository : IVehicleRepository
{
    private readonly FleetDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly ILogger<VehicleRepository> _logger;
    private const string AllVehiclesCacheKey = "vehicles:all";

    public VehicleRepository(FleetDbContext context, IMemoryCache cache, ILogger<VehicleRepository> logger)
    {
        _context = context;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<Vehicle?> GetByPlateNumberAsync(string plateNumber, CancellationToken ct = default)
        => await _context.Vehicles.FirstOrDefaultAsync(v => v.PlateNumber.Value == plateNumber.ToUpperInvariant(), ct);

    public async Task<IEnumerable<Vehicle>> GetAllAsync(CancellationToken ct = default)
    {
        // Save results into memory so after this we get data from memory
        if (_cache.TryGetValue(AllVehiclesCacheKey, out IEnumerable<Vehicle>? cached) && cached is not null)
        {
            _logger.LogDebug("Returning vehicles from cache");
            return cached;
        }

        var vehicles = await _context.Vehicles.ToListAsync(ct);
        _cache.Set(AllVehiclesCacheKey, vehicles, TimeSpan.FromMinutes(5));
        return vehicles;
    }

    // Filtering
    public async Task<IEnumerable<Vehicle>> GetByStatusAsync(VehicleStatus status, CancellationToken ct = default)
        => await _context.Vehicles.Where(v => v.Status == status).ToListAsync(ct);

    public async Task<IEnumerable<Vehicle>> GetByTypeAsync(VehicleType type, CancellationToken ct = default)
        => await _context.Vehicles.Where(v => v.Type == type).ToListAsync(ct);
    
    // --------------------------------------------------------------------------------------------------------------

    public async Task AddAsync(Vehicle vehicle, CancellationToken ct = default)
    {
        await _context.Vehicles.AddAsync(vehicle, ct);
        InvalidateCache();
    }

    public void Update(Vehicle vehicle)
    {
        _context.Vehicles.Update(vehicle);
        InvalidateCache();
    }

    public void Delete(Vehicle vehicle)
    {
        _context.Vehicles.Remove(vehicle);
        InvalidateCache();
    }

    // After writing again, we clear the cache.
    private void InvalidateCache() => _cache.Remove(AllVehiclesCacheKey);
}