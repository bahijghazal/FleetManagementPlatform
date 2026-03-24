using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Enums;
using TripService.Application.DTOs;
using TripService.Application.Interfaces;
using TripService.Application.Mapping;
using TripService.Domain.Entities;
using TripService.Domain.Enums;
using TripService.Domain.Events;
using TripService.Domain.Repositories;
using Microsoft.Extensions.Logging;
using TripService.Application.Pricing;

namespace TripService.Application.Services;

public sealed class TripAppService : ITripService
{
    private readonly ITripRepository _tripRepo;
    private readonly IVehicleCacheRepository _vehicleCache;
    private readonly IDriverCacheRepository _driverCache;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublisher _eventPublisher;
    private readonly ITripTrackingNotifier _notifier;
    private readonly ILogger<TripAppService> _logger;
    private readonly TripCostCalculator _costCalculator;

    public TripAppService(
        ITripRepository tripRepo,
        IVehicleCacheRepository vehicleCache,
        IDriverCacheRepository driverCache,
        IUnitOfWork unitOfWork,
        IEventPublisher eventPublisher,
        ITripTrackingNotifier notifier,
        TripCostCalculator costCalculator,
        ILogger<TripAppService> logger)
    {
        _tripRepo = tripRepo;
        _vehicleCache = vehicleCache;
        _driverCache = driverCache;
        _unitOfWork = unitOfWork;
        _eventPublisher = eventPublisher;
        _notifier = notifier;
        _costCalculator = costCalculator;
        _logger = logger;
    }

    // Create trip based on the request
    public async Task<TripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default)
    {
        var start = TripMapper.ToLocation(request.StartLocation);  // Create start location using the Mapper
        var end = TripMapper.ToLocation(request.EndLocation);// Create end location using the mapper
        var trip = new Trip(Guid.NewGuid(), start, end);

        await _tripRepo.AddAsync(trip, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Trip {TripId} created", trip.Id);
        return TripMapper.ToResponse(trip);
    }

    // Get Single trip by ID
    public async Task<TripResponse> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var trip = await _tripRepo.GetByIdWithLogsAsync(id, ct) ?? throw new TripNotFoundException(id);
        return TripMapper.ToResponse(trip);
    }

    // Method that accepts a filter object and filter trips by it.
    public async Task<IEnumerable<TripResponse>> GetFilteredAsync(TripFilterRequest filter, CancellationToken ct = default)
    {
        var trips = await _tripRepo.GetFilteredAsync(filter.DriverId, filter.VehicleId, filter.From, filter.To, filter.Status, ct);
        return trips.Select(TripMapper.ToResponse);
    }

    // Assign Vehicle and driver to trip
    public async Task<TripResponse> AssignAsync(Guid tripId, AssignTripRequest request, CancellationToken ct = default)
    {
        var trip = await _tripRepo.GetByIdAsync(tripId, ct) ?? throw new TripNotFoundException(tripId);

        // Check availability against Local Vehicle Cache
        var vehicleCache = await _vehicleCache.GetByIdAsync(request.VehicleId, ct);
        if (vehicleCache is null || vehicleCache.Status != "Active") // Validate Vehicle Status
            throw new VehicleNotAvailableException(request.VehicleId, "Vehicle is not Active in fleet cache.");

        // Check availability against Local Driver Cache
        var driverCache = await _driverCache.GetByIdAsync(request.DriverId, ct);
        if (driverCache is null || driverCache.Status != "Available") // Validate Driver Status
            throw new DriverNotAvailableException(request.DriverId, "Driver is not Available in fleet cache.");

        trip.AssignVehicleAndDriver(request.VehicleId, request.DriverId);
        _tripRepo.Update(trip);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("Trip {TripId} assigned to Vehicle {VehicleId} Driver {DriverId}",
            tripId, request.VehicleId, request.DriverId);
        return TripMapper.ToResponse(trip);
    }

    // Start trip and change state
    public async Task<TripResponse> StartAsync(Guid tripId, CancellationToken ct = default)
    {
        var trip = await _tripRepo.GetByIdAsync(tripId, ct) ?? throw new TripNotFoundException(tripId);

        trip.Start();
        _tripRepo.Update(trip);
        await _unitOfWork.SaveChangesAsync(ct);
        

        // Publishes trip.stated domain event
        foreach (var domainEvent in trip.DomainEvents)
        {
            if (domainEvent is TripStartedEvent e)
            {
                await _eventPublisher.PublishAsync(
                    new { e.TripId, e.VehicleId, e.DriverId, e.OccurredOn },
                    "trip.started", ct);
            }
        }
        trip.ClearDomainEvents();

        _logger.LogInformation("Trip {TripId} started", tripId);
        return TripMapper.ToResponse(trip);
    }

    // Same as start async but for trip.completed event.
    public async Task<TripResponse> CompleteAsync(Guid tripId, CancellationToken ct = default)
    {
        var trip = await _tripRepo.GetByIdWithLogsAsync(tripId, ct) ?? throw new TripNotFoundException(tripId);

        trip.Complete();
        _tripRepo.Update(trip);
        await _unitOfWork.SaveChangesAsync(ct);

        foreach (var domainEvent in trip.DomainEvents)
        {
            if (domainEvent is TripCompletedEvent e)
            {
                await _eventPublisher.PublishAsync(
                    new { e.TripId, e.VehicleId, e.DriverId, e.DistanceKm, e.OccurredOn },
                    "trip.completed", ct);
            }
        }
        trip.ClearDomainEvents();

        _logger.LogInformation("Trip {TripId} completed with {DistanceKm}km", tripId, trip.DistanceKm);
        return TripMapper.ToResponse(trip);
    }

    // Creating an invoice wrapping everything into invoice including Money
    // No events are published, we self contain billing here
    // public async Task<TripResponse> InvoiceAsync(Guid tripId, InvoiceTripRequest request, CancellationToken ct = default)
    // {
    //     var trip = await _tripRepo.GetByIdAsync(tripId, ct) ?? throw new TripNotFoundException(tripId);
    //
    //     var cost = new Money(request.Amount, request.Currency);
    //     trip.Invoice(cost);
    //     _tripRepo.Update(trip);
    //     await _unitOfWork.SaveChangesAsync(ct);
    //
    //     _logger.LogInformation("Trip {TripId} invoiced for {Amount} {Currency}",
    //         tripId, request.Amount, request.Currency);
    //     return TripMapper.ToResponse(trip);
    // }
    public async Task<TripInvoiceResponse> InvoiceWithCalculatedCostAsync(
        Guid tripId, CancellationToken ct = default)
    {
        var trip = await _tripRepo.GetByIdAsync(tripId, ct)
                   ?? throw new TripNotFoundException(tripId);

        if (trip.Status != TripStatus.Completed)
            throw new InvalidTripOperationException(
                $"Trip must be Completed before invoicing (current: {trip.Status}).");

        if (!trip.VehicleId.HasValue)
            throw new InvalidTripOperationException("Trip has no assigned vehicle.");

        // Resolve vehicle type from the local read cache
        var vehicleCache = await _vehicleCache.GetByIdAsync(trip.VehicleId.Value, ct);
        var vehicleType = vehicleCache is not null
                          && Enum.TryParse<VehicleType>(vehicleCache.Type, ignoreCase: true, out var parsed)
            ? parsed
            : VehicleType.Sedan; // safe default

        var context = new CostCalculationContext
        {
            DistanceKm    = trip.DistanceKm ?? 0m,
            VehicleType   = vehicleType,
            StartTimeUtc  = trip.StartTime ?? trip.EndTime!.Value,
            EndTimeUtc    = trip.EndTime!.Value
        };

        var (total, breakdown) = _costCalculator.Calculate(context);

        trip.Invoice(total);
        _tripRepo.Update(trip);
        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Trip {TripId} invoiced: {Amount} {Currency}",
            tripId, total.Amount, total.Currency);

        var breakdownDto = new CostBreakdownDto(
            breakdown.TotalAmount,
            breakdown.Currency,
            breakdown.Contributions
                .Select(c => new StrategyContributionDto(c.StrategyName, c.Amount, c.Currency))
                .ToList());

        return new TripInvoiceResponse(tripId, breakdownDto, TripMapper.ToResponse(trip));
    }

    public async Task<TripLogResponse> RecordLocationAsync(
        Guid tripId, RecordLocationRequest request, CancellationToken ct = default)
    {
        // Load trips with their logs
        var trip = await _tripRepo.GetByIdWithLogsAsync(tripId, ct) ?? throw new TripNotFoundException(tripId);

        // Create location object and append its log
        var location = new Location(request.Latitude, request.Longitude, request.Address);
        trip.AddLog(location, request.SpeedKmh);
        _tripRepo.Update(trip);
        await _unitOfWork.SaveChangesAsync(ct);

        var log = trip.Logs.Last();

        // Broadcast updates in real time
        await _notifier.BroadcastLocationUpdateAsync(
            tripId,
            request.Latitude, request.Longitude, request.Address,
            request.SpeedKmh, log.Timestamp, ct);

        return TripMapper.ToLogResponse(log);
    }
}