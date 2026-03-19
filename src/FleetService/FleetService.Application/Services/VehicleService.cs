using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Application.DTOs;
using FleetService.Application.Interfaces;
using FleetService.Application.Mapping;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.Events;
using FleetService.Domain.Repositories;
using FleetService.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace FleetService.Application.Services;

public sealed class VehicleService : IVehicleService
{
    // Data Access
    private readonly IVehicleRepository _vehicleRepo;
    private readonly IDriverRepository _driverRepo;
    // ----------------------------------------------
    // Transaction Management
    private readonly IUnitOfWork _unitOfWork;
    // ----------------------------------------------
    private readonly IEventPublisher _eventPublisher; // Used for RabbitMQ
    private readonly ILogger<VehicleService> _logger;

    public VehicleService(
        IVehicleRepository vehicleRepo,
        IDriverRepository driverRepo,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ILogger<VehicleService> logger)
    {
        _vehicleRepo = vehicleRepo;
        _driverRepo = driverRepo;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }
    // =========================== CRUD Operations ===========================

    // CreateVehicleRequest is a request DTO
    public async Task<VehicleResponse> CreateAsync(CreateVehicleRequest request, CancellationToken ct = default)
    {
        var existing = await _vehicleRepo.GetByPlateNumberAsync(request.PlateNumber, ct);
        // Checks if platenumber already exist.
        if (existing is not null)
        {
            throw new AlreadyAssignedException($"A vehicle with plate '{request.PlateNumber}' already exists.");
        }

        var plate = new PlateNumber(request.PlateNumber);
        var vehicle = new Vehicle(Guid.NewGuid(), plate, request.Model, request.Year, request.Type);

        await _vehicleRepo.AddAsync(vehicle, ct);
        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Vehicle {VehicleId} created with plate {Plate}", vehicle.Id, plate.Value);
        
        return VehicleMapper.ToResponse(vehicle);
    }

    // Get vehicle by ID if exist, if not throw VehicleNotFoundException
    public async Task<VehicleResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(id, ct) ?? throw new VehicleNotFoundException(id);
        return VehicleMapper.ToResponse(vehicle);
    }

    public async Task<IEnumerable<VehicleResponse>> GetAllAsync(VehicleStatus? status, VehicleType? type, CancellationToken ct = default)
    {
        IEnumerable<Vehicle> vehicles;
        // Filtering by Status and/or type 
        if (status.HasValue)
            vehicles = await _vehicleRepo.GetByStatusAsync(status.Value, ct);
        else if (type.HasValue)
            vehicles = await _vehicleRepo.GetByTypeAsync(type.Value, ct);
        else
            vehicles = await _vehicleRepo.GetAllAsync(ct);

        // Vehicles will be already filtered by the above if on the status so now we filter again by type.
        if (type.HasValue && status.HasValue)
            vehicles = vehicles.Where(v => v.Type == type.Value);

        return vehicles.Select(VehicleMapper.ToResponse);
    }

    // Method to allow modification on a vehicle
    public async Task<VehicleResponse> UpdateAsync(Guid id, UpdateVehicleRequest request, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(id, ct) ?? throw new VehicleNotFoundException(id);

        vehicle.Update(request.Model, request.Year, request.Type);
        _vehicleRepo.Update(vehicle);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Vehicle {VehicleId} updated", id);
        return VehicleMapper.ToResponse(vehicle);
    }

    // Deletion of a vehicle
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(id, ct) ?? throw new VehicleNotFoundException(id);

        _vehicleRepo.Delete(vehicle);
        await _unitOfWork.SaveChangesAsync(ct);
        _logger.LogInformation("Vehicle {VehicleId} deleted", id);
    }
    
    // =========================== CRUD Operations ===========================

    // Domain Operations

    // Transition vehicle from status to status
    public async Task<VehicleResponse> TransitionStatusAsync(Guid id, TransitionVehicleStatusRequest request, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(id, ct) ?? throw new VehicleNotFoundException(id);

        // Use method to transition from status to status, this is validated internally in TransitionTo method.
        vehicle.TransitionTo(request.NewStatus);
        _vehicleRepo.Update(vehicle);
        await _unitOfWork.SaveChangesAsync(ct);

        // Publish domain events, so all services listening to RabbitMQ channel will be able to know
        foreach (var domainEvent in vehicle.DomainEvents)
        {
            if (domainEvent is VehicleStatusChangedEvent e)
            {
                await _eventPublisher.PublishAsync(new
                {
                    VehicleId = e.VehicleId,
                    OldStatus = e.OldStatus.ToString(), 
                    NewStatus = e.NewStatus.ToString(), 
                    OccurredOn = e.OccurredOn
                }, "fleet.vehicle.status_changed", ct);
            }
        }
        vehicle.ClearDomainEvents();

        _logger.LogInformation("Vehicle {VehicleId} transitioned to {Status}", id, request.NewStatus);
        return VehicleMapper.ToResponse(vehicle);
    }

    // Assign Driver to a vehicle
    public async Task<VehicleResponse> AssignDriverAsync(Guid vehicleId, AssignDriverRequest request, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(vehicleId, ct) ?? throw new VehicleNotFoundException(vehicleId);
        var driver = await _driverRepo.GetByIdAsync(request.DriverId, ct) ?? throw new DriverNotFoundException(request.DriverId);

        // Domain rules are enforced inside AssignDriver and AssignVehicle
        vehicle.AssignDriver(driver.Id);
        driver.AssignVehicle(vehicle.Id);

        _vehicleRepo.Update(vehicle);
        _driverRepo.Update(driver);
        await _unitOfWork.SaveChangesAsync(ct);
        // For publishing
        foreach (var domainEvent in vehicle.DomainEvents)
        {
            if (domainEvent is DriverAssignedEvent e)
            {
                await _eventPublisher.PublishAsync(new { e.VehicleId, e.DriverId, e.OccurredOn }, "fleet.driver.assigned", ct);
            }
        }
        vehicle.ClearDomainEvents();
        _logger.LogInformation("Driver {DriverId} assigned to Vehicle {VehicleId}", request.DriverId, vehicleId);
        
        return VehicleMapper.ToResponse(vehicle);
    }

    // Unassigning driver
    public async Task<VehicleResponse> UnassignDriverAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await _vehicleRepo.GetByIdAsync(vehicleId, ct) ?? throw new VehicleNotFoundException(vehicleId);

        if (!vehicle.DriverId.HasValue)
        {
            return VehicleMapper.ToResponse(vehicle);
        }
        var driver = await _driverRepo.GetByIdAsync(vehicle.DriverId.Value, ct);

        vehicle.UnassignDriver();
        driver?.UnassignVehicle();

        _vehicleRepo.Update(vehicle);
        if (driver is not null)
        {
            _driverRepo.Update(driver);
        }
        await _unitOfWork.SaveChangesAsync(ct);
        foreach (var domainEvent in vehicle.DomainEvents)
        {
            if (domainEvent is DriverUnassignedEvent e)
            {
                await _eventPublisher.PublishAsync(new { e.VehicleId, e.DriverId, e.OccurredOn }, "fleet.driver.unassigned", ct);
            }
        }
        vehicle.ClearDomainEvents();
        _logger.LogInformation("Driver unassigned from Vehicle {VehicleId}", vehicleId);
       
        return VehicleMapper.ToResponse(vehicle);
    }
}