using FleetManagementPlatform.Shared.Domain.Base;
using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetManagementPlatform.Shared.Exceptions;
using TripService.Domain.Enums;
using TripService.Domain.Events;

namespace TripService.Domain.Entities;

public sealed class Trip : AggregateRoot
{
    public Guid? VehicleId { get; private set; }
    public Guid? DriverId { get; private set; }
    public Location StartLocation { get; private set; }
    public Location EndLocation { get; private set; }
    public TripStatus Status { get; private set; }
    public DateTime? StartTime { get; private set; }
    public DateTime? EndTime { get; private set; }
    public decimal? DistanceKm { get; private set; }
    public Money? Cost { get; private set; }

    private readonly List<TripLog> _logs = new();
    public IReadOnlyCollection<TripLog> Logs => _logs.AsReadOnly();

    private Trip() { StartLocation = null!; EndLocation = null!; }

    public Trip(Guid id, Location startLocation, Location endLocation)
    {
        Id = id;
        StartLocation = startLocation;
        EndLocation = endLocation;
        Status = TripStatus.Requested;
    }

    // Assign a driver and a vehicle to a trip
    public void AssignVehicleAndDriver(Guid vehicleId, Guid driverId)
    {
        if (Status != TripStatus.Requested)
        {
            throw new InvalidTripOperationException($"Trip can only be assigned from Requested status (current: {Status}).");
            
        }

        VehicleId = vehicleId;
        DriverId = driverId;
        Status = TripStatus.Assigned;
    }

    public void Start()
    {
        // Validate that a trip is assigned before start
        if (Status != TripStatus.Assigned)
        {
            throw new InvalidTripOperationException($"Trip can only be started from Assigned status (current: {Status}).");
            
        }
        // Start a trip and emit the trip started event.
        Status = TripStatus.InProgress;
        StartTime = DateTime.UtcNow;
        AddDomainEvent(new TripStartedEvent(Id, VehicleId!.Value, DriverId!.Value));
    }

    // Recording GPS location logs during a trip
    public void AddLog(Location location, decimal? speedKmh)
    {
        if (Status != TripStatus.InProgress)
        {
            throw new InvalidTripOperationException("Location logs can only be added to InProgress trips.");
        }

        var log = new TripLog(Guid.NewGuid(), Id, location, DateTime.UtcNow, speedKmh);
        _logs.Add(log);
    }

    public void Complete()
    {
        if (Status != TripStatus.InProgress)
        {
            throw new InvalidTripOperationException($"Trip can only be completed from InProgress status (current: {Status}).");
            
        }

        EndTime = DateTime.UtcNow;
        DistanceKm = CalculateDistanceFromLogs();
        Status = TripStatus.Completed;
        AddDomainEvent(new TripCompletedEvent(Id, VehicleId!.Value, DriverId!.Value, DistanceKm.Value));
    }

    public void Invoice(Money cost)
    {
        if (Status != TripStatus.Completed)
        {
            throw new InvalidTripOperationException($"Trip can only be invoiced from Completed status (current: {Status}).");
        }

        Cost = cost;
        Status = TripStatus.Invoiced;
    }

    private decimal CalculateDistanceFromLogs()
    {
        if (_logs.Count < 2) return 0; // We need at least two points to calculate the distance

        var ordered = _logs.OrderBy(l => l.Timestamp).ToList(); // order logs so trips are processed correctly
        double total = 0;
        for (int i = 1; i < ordered.Count; i++)
            total += ordered[i - 1].Location.DistanceTo(ordered[i].Location);

        return (decimal)total;
    }
}