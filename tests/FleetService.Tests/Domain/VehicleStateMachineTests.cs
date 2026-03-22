using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace FleetService.Tests.Domain;

public sealed class VehicleStateMachineTests
{
    private static Vehicle CreateVehicle()
    => new(Guid.NewGuid(), new PlateNumber("A1234"), "Toyota Camry", 2022, VehicleType.Sedan);
    
    [Fact]
    public void NewVehicle_ShouldHave_RegisteredStatus()
    {
        var vehicle = CreateVehicle();
        vehicle.Status.Should().Be(VehicleStatus.Registered);
    }

    [Fact]
    public void Registered_To_Active_ShouldSucceed()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.Status.Should().Be(VehicleStatus.Active);
    }

    [Fact]
    public void Active_To_InMaintenance_ShouldSucceed()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.TransitionTo(VehicleStatus.InMaintenance);
        vehicle.Status.Should().Be(VehicleStatus.InMaintenance);
    }

    [Fact]
    public void InMaintenance_To_Active_ShouldSucceed()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.TransitionTo(VehicleStatus.InMaintenance);
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.Status.Should().Be(VehicleStatus.Active);
    }

    [Fact]
    public void Active_To_Decommissioned_ShouldSucceed()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.TransitionTo(VehicleStatus.Decommissioned);
        vehicle.Status.Should().Be(VehicleStatus.Decommissioned);
    }

    [Fact]
    public void InMaintenance_To_Decommissioned_ShouldSucceed()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.TransitionTo(VehicleStatus.InMaintenance);
        vehicle.TransitionTo(VehicleStatus.Decommissioned);
        vehicle.Status.Should().Be(VehicleStatus.Decommissioned);
    }

    [Fact]
    public void Registered_To_InMaintenance_ShouldThrow_InvalidStateTransition()
    {
        var vehicle = CreateVehicle();
        var act = () => vehicle.TransitionTo(VehicleStatus.InMaintenance);
        act.Should().Throw<InvalidStateTransitionException>()
           .WithMessage("*Registered*InMaintenance*");
    }

    [Fact]
    public void Registered_To_Decommissioned_ShouldThrow_InvalidStateTransition()
    {
        var vehicle = CreateVehicle();
        var act = () => vehicle.TransitionTo(VehicleStatus.Decommissioned);
        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void Decommissioned_To_Active_ShouldThrow_InvalidStateTransition()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.TransitionTo(VehicleStatus.Decommissioned);

        var act = () => vehicle.TransitionTo(VehicleStatus.Active);
        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void Decommission_WithAssignedDriver_ShouldThrow_DecommissionGuard()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);
        vehicle.AssignDriver(Guid.NewGuid());

        var act = () => vehicle.TransitionTo(VehicleStatus.Decommissioned);
        act.Should().Throw<DecommissionGuardException>()
           .WithMessage($"*{vehicle.Id}*cannot be decommissioned*");
    }

    [Fact]
    public void TransitionTo_SameStatus_ShouldBeNoOp()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Registered);
        vehicle.Status.Should().Be(VehicleStatus.Registered);
        vehicle.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void ValidTransition_ShouldRaise_VehicleStatusChangedEvent()
    {
        var vehicle = CreateVehicle();
        vehicle.TransitionTo(VehicleStatus.Active);

        vehicle.DomainEvents.Should().ContainSingle();
        var evt = vehicle.DomainEvents.First();
        evt.Should().BeOfType<FleetService.Domain.Events.VehicleStatusChangedEvent>();
    }
}