using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace FleetService.Tests.Domain;

public sealed class VehicleAssignmentTests
{
    private static Vehicle CreateActiveVehicle()
    {
        var v = new Vehicle(Guid.NewGuid(), new PlateNumber("B9999"), "Honda Civic", 2021, VehicleType.Sedan);
        v.TransitionTo(VehicleStatus.Active);
        return v;
    }

    [Fact]
    public void AssignDriver_ToActiveVehicle_ShouldSucceed()
    {
        var vehicle = CreateActiveVehicle();
        var driverId = Guid.NewGuid();

        vehicle.AssignDriver(driverId);

        vehicle.DriverId.Should().Be(driverId);
    }

    [Fact]
    public void AssignDriver_ToRegisteredVehicle_ShouldThrow_VehicleNotAvailable()
    {
        var vehicle = new Vehicle(Guid.NewGuid(), new PlateNumber("C1"), "Ford", 2020, VehicleType.Van);
        var act = () => vehicle.AssignDriver(Guid.NewGuid());
        act.Should().Throw<VehicleNotAvailableException>();
    }

    [Fact]
    public void AssignDriver_WhenAlreadyAssigned_ShouldThrow_AlreadyAssigned()
    {
        var vehicle = CreateActiveVehicle();
        vehicle.AssignDriver(Guid.NewGuid());

        var act = () => vehicle.AssignDriver(Guid.NewGuid());
        act.Should().Throw<AlreadyAssignedException>();
    }

    [Fact]
    public void UnassignDriver_ShouldClearDriverId()
    {
        var vehicle = CreateActiveVehicle();
        vehicle.AssignDriver(Guid.NewGuid());
        vehicle.UnassignDriver();

        vehicle.DriverId.Should().BeNull();
    }

    [Fact]
    public void UpdateMileage_ShouldIncrementCorrectly()
    {
        var vehicle = CreateActiveVehicle();
        vehicle.UpdateMileage(150.5m);
        vehicle.UpdateMileage(50.0m);

        vehicle.Mileage.Should().Be(200.5m);
    }

    [Fact]
    public void UpdateMileage_WithNegativeValue_ShouldThrow()
    {
        var vehicle = CreateActiveVehicle();
        var act = () => vehicle.UpdateMileage(-10m);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}