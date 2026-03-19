using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Application.DTOs;
using FleetService.Application.Interfaces;
using FleetService.Application.Mapping;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.Repositories;
using FleetService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace FleetService.Application.Services;

public sealed class DriverService : IDriverService
{
    // Data Access
    private readonly IDriverRepository _driverRepo;
    private readonly IVehicleRepository _vehicleRepo;
    // Transaction Management
    private readonly IUnitOfWork _unitOfWork;
    // -----------------------------------------------------
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<DriverService> _logger;

    public DriverService(
        IDriverRepository driverRepo,
        IVehicleRepository vehicleRepo,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ILogger<DriverService> logger)
    {
        _driverRepo = driverRepo;
        _vehicleRepo = vehicleRepo;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    // Create Driver
    public async Task<DriverResponse> CreateAsync(CreateDriverRequest request, CancellationToken ct = default)
    {
        var existing = await _driverRepo.GetByLicenseNumberAsync(request.LicenseNumber, ct);
        if (existing is not null)
        {
            throw new AlreadyAssignedException($"A driver with license '{request.LicenseNumber}' already exists.");
        }

        var license = new LicenseNumber(request.LicenseNumber);
        var driver = new Driver(Guid.NewGuid(), request.FirstName, request.LastName, license, request.LicenseExpiry);

        await _driverRepo.AddAsync(driver, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        
        await _eventPublisher.PublishAsync(new
        {
            DriverId = driver.Id,
            OldStatus = driver.Status.ToString(),
            NewStatus = driver.Status.ToString(),
            OccurredOn = DateTime.UtcNow
        }, "fleet.driver.status_changed", ct);
        
        _logger.LogInformation("Driver {DriverId} created", driver.Id);
        
        return DriverMapper.ToResponse(driver);
    }

    // Get Driver by ID
    public async Task<DriverResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var driver = await _driverRepo.GetByIdAsync(id, ct) ?? throw new DriverNotFoundException(id);
        return DriverMapper.ToResponse(driver);
    }

    // Get All Drivers
    public async Task<IEnumerable<DriverResponse>> GetAllAsync(DriverStatus? status, CancellationToken ct = default)
    {
        IEnumerable<Driver> drivers = status.HasValue ? await _driverRepo.GetByStatusAsync(status.Value, ct) : await _driverRepo.GetAllAsync(ct);
        return drivers.Select(DriverMapper.ToResponse);
    }

    // Update Driver
    public async Task<DriverResponse> UpdateAsync(Guid id, UpdateDriverRequest request, CancellationToken ct = default)
    {
        var driver = await _driverRepo.GetByIdAsync(id, ct) ?? throw new DriverNotFoundException(id);

        driver.Update(request.FirstName, request.LastName, request.LicenseExpiry);
        _driverRepo.Update(driver);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Driver {DriverId} updated", id);
        return DriverMapper.ToResponse(driver);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var driver = await _driverRepo.GetByIdAsync(id, ct) ?? throw new DriverNotFoundException(id);

        _driverRepo.Delete(driver);
        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Driver {DriverId} deleted", id);
    }

    public async Task<DriverResponse> AssignVehicleAsync(
        Guid driverId, AssignVehicleRequest request, CancellationToken ct = default)
    {
        var driver = await _driverRepo.GetByIdAsync(driverId, ct) ?? throw new DriverNotFoundException(driverId);
        var vehicle = await _vehicleRepo.GetByIdAsync(request.VehicleId, ct) ?? throw new VehicleNotFoundException(request.VehicleId);

        driver.AssignVehicle(vehicle.Id);
        vehicle.AssignDriver(driver.Id);

        _driverRepo.Update(driver);
        _vehicleRepo.Update(vehicle);
        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Driver {DriverId} assigned to Vehicle {VehicleId}", driverId, request.VehicleId);
       
        return DriverMapper.ToResponse(driver);
    }

    public async Task<DriverResponse> UnassignVehicleAsync(Guid driverId, CancellationToken ct = default)
    {
        var driver = await _driverRepo.GetByIdAsync(driverId, ct) ?? throw new DriverNotFoundException(driverId);

        if (!driver.VehicleId.HasValue)
        {
            return DriverMapper.ToResponse(driver);
        }

        var vehicle = await _vehicleRepo.GetByIdAsync(driver.VehicleId.Value, ct);

        driver.UnassignVehicle();
        vehicle?.UnassignDriver();
        _driverRepo.Update(driver);
        if (vehicle is not null)
        {
            _vehicleRepo.Update(vehicle);
        }
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Driver {DriverId} unassigned from vehicle", driverId);
        return DriverMapper.ToResponse(driver);
    }
}