using FleetManagementPlatform.Shared.Domain.Base;
using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Enums;
using FleetService.Domain.Events;
using FleetService.Domain.ValueObjects;

namespace FleetService.Domain.Entities;

public class Vehicle : AggregateRoot
{
	public PlateNumber PlateNumber { get; private set; }
	public string Model { get; private set; }
	public int Year { get; private set; }
	public VehicleType Type { get; private set; }
	public VehicleStatus Status { get; private set; }
	public decimal Mileage { get; private set; }
	public Guid? DriverId { get; private set; }


	private Vehicle()
	{
		PlateNumber = null!;
		Model = null!;
	}

	public Vehicle(
		Guid id,
		PlateNumber plateNumber,
		string model,
		int year,
		VehicleType type)
	{
		// ============================= Validation =============================
		if (string.IsNullOrWhiteSpace(model))
		{
			throw new ArgumentException("Model cannot be empty.", nameof(model));
		}

		if (year < 1900 || year > DateTime.UtcNow.Year + 1)
		{
			throw new ArgumentOutOfRangeException(nameof(year), "Invalid manufacturing year.");
		}
		// ============================ End Validation ===========================
		Id = id;
		PlateNumber = plateNumber;
		Model = model;
		Year = year;
		Type = type;
		Status = VehicleStatus.Registered;
		Mileage = 0;
	}
	
	// ========================== Methods ==========================
	public void TransitionTo(VehicleStatus newStatus)
    {
        if (Status == newStatus) return;

        var allowed = GetAllowedTransitions(Status);
	        // Throw invalid transition state in case of a miss chosen status
        if (!allowed.Contains(newStatus))
        {
	        throw new InvalidStateTransitionException("Vehicle", Status.ToString(), newStatus.ToString());
        }
		//We cannot decommission a vehicle if it already has an assigned driver
        if (newStatus == VehicleStatus.Decommissioned && DriverId.HasValue)
        {
	        throw new DecommissionGuardException(Id);
        }
		// Status Update
        var old = Status;
        Status = newStatus;
        AddDomainEvent(new VehicleStatusChangedEvent(Id, old, newStatus)); // Send out that VehicleStatusChangedEvent
    }

    public void AssignDriver(Guid driverId)
    {
        if (DriverId.HasValue) // Vehicle already has a driver
        {
	        throw new AlreadyAssignedException(
                $"Vehicle '{Id}' already has driver '{DriverId}' assigned.");
	        
        }
        if (Status != VehicleStatus.Active) // Can't assign driver to already active vehicle
        {
	        throw new VehicleNotAvailableException(Id,
                $"Vehicle must be Active to assign a driver (current: {Status}).");
	        
        }

        DriverId = driverId;
        AddDomainEvent(new DriverAssignedEvent(Id, driverId));
    }

    public void UnassignDriver()
    {
        if (!DriverId.HasValue) return;

        var oldDriverId = DriverId.Value;
        DriverId = null;
        AddDomainEvent(new DriverUnassignedEvent(Id, oldDriverId));
    }

    public void UpdateMileage(decimal addedKm)
    {
	    if (addedKm < 0)
	    {
		    throw new ArgumentOutOfRangeException(nameof(addedKm), "Additional km cannot be negative.");
	    }
        Mileage += addedKm;
    }

    public void Update(string model, int year, VehicleType type)
    {
	    if (string.IsNullOrWhiteSpace(model))
	    {
		    throw new ArgumentException("Model cannot be empty.", nameof(model));
	    }

	    if (year < 1900 || year > DateTime.UtcNow.Year + 1)
	    {
		    throw new ArgumentOutOfRangeException(nameof(year), "Invalid manufacturing year.");
	    }

        Model = model;
        Year = year;
        Type = type;
    }

    // Creating the rules based on the requirements and logic
    // So now allowed statuses following the current status can be checked and verified
    private static IEnumerable<VehicleStatus> GetAllowedTransitions(VehicleStatus from)
        => from switch
        {
            VehicleStatus.Registered     => new[] { VehicleStatus.Active },
            VehicleStatus.Active         => new[] { VehicleStatus.InMaintenance, VehicleStatus.Decommissioned },
            VehicleStatus.InMaintenance  => new[] { VehicleStatus.Active, VehicleStatus.Decommissioned },
            VehicleStatus.Decommissioned => Array.Empty<VehicleStatus>(),
            _                            => Array.Empty<VehicleStatus>()
        };
	
}