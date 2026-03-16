using FleetManagementPlatform.Shared.Domain.Base;
using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Enums;
using FleetService.Domain.Events;
using FleetService.Domain.ValueObjects;

namespace FleetService.Domain.Entities;

public sealed class Driver : AggregateRoot
{
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public LicenseNumber LicenseNumber { get; private set; }
    public DateTime LicenseExpiry { get; private set; }
    public DriverStatus Status { get; private set; }
    public Guid? VehicleId { get; private set; }

    private Driver() { FirstName = null!; LastName = null!; LicenseNumber = null!; }

    public Driver(
        Guid id,
        string firstName,
        string lastName,
        LicenseNumber licenseNumber,
        DateTime licenseExpiry)
    {
        // ================== Validation ==================
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("First name cannot be empty.", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Last name cannot be empty.", nameof(lastName));
        }
        // ================== End Validation ==================
        Id = id;
        FirstName = firstName;
        LastName = lastName;
        LicenseNumber = licenseNumber;
        LicenseExpiry = licenseExpiry;
        Status = DriverStatus.Available;
    }

    // ===================== Methods =====================
    public bool IsLicenseValid() => LicenseExpiry > DateTime.UtcNow;
    

    public void AssignVehicle(Guid vehicleId)
    {
        if (!IsLicenseValid())
        {
            throw new LicenseExpiredException(Id);
        }
        if (VehicleId.HasValue)
        {
            throw new AlreadyAssignedException(
                $"Driver '{Id}' is already assigned to vehicle '{VehicleId}'.");
            
        }
        if (Status != DriverStatus.Available)
        {
            throw new DriverNotAvailableException(Id,
                $"Driver must be Available (current: {Status}).");
            
        }

        VehicleId = vehicleId;
    }

    public void UnassignVehicle()
    {
        VehicleId = null;
    }

    public void SetOnTrip()
    {
        if (Status != DriverStatus.Available)
        {
            throw new DriverNotAvailableException(Id,
                $"Driver must be Available to start a trip (current: {Status}).");
        }

        var old = Status;
        Status = DriverStatus.OnTrip;
        AddDomainEvent(new DriverStatusChangedEvent(Id, old, Status));
    }

    public void SetAvailable()
    {
        var old = Status;
        Status = DriverStatus.Available;
        AddDomainEvent(new DriverStatusChangedEvent(Id, old, Status));
    }

    public void Deactivate()
    {
        var old = Status;
        Status = DriverStatus.Inactive;
        AddDomainEvent(new DriverStatusChangedEvent(Id, old, Status));
    }

    public void Update(string firstName, string lastName, DateTime licenseExpiry)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("First name cannot be empty.", nameof(firstName));
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("Last name cannot be empty.", nameof(lastName));
        }

        FirstName = firstName;
        LastName = lastName;
        LicenseExpiry = licenseExpiry;
    }
}