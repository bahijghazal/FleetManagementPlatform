using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetManagementPlatform.Shared.Exceptions;
using FluentAssertions;
using TripService.Domain.Entities;
using TripService.Domain.Enums;
using TripService.Domain.Events;
using Xunit;

namespace TripService.Tests.Domain;

public sealed class TripLifecycleTests
{
    private static Location Loc(string addr = "Test Address")
        => new(10.0, 20.0, addr);

    private static Trip CreateTrip()
        => new(Guid.NewGuid(), Loc("Start"), Loc("End"));

    [Fact]
    public void NewTrip_ShouldHave_RequestedStatus()
    {
        var trip = CreateTrip();
        trip.Status.Should().Be(TripStatus.Requested);
    }

    [Fact]
    public void Assign_FromRequested_ShouldSucceed()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Status.Should().Be(TripStatus.Assigned);
    }

    [Fact]
    public void Assign_FromInProgress_ShouldThrow_InvalidTripOperation()
    {
        var trip = CreateTrip();
        var vId = Guid.NewGuid();
        var dId = Guid.NewGuid();
        trip.AssignVehicleAndDriver(vId, dId);
        trip.Start();

        var act = () => trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        act.Should().Throw<InvalidTripOperationException>();
    }

    [Fact]
    public void Start_FromAssigned_ShouldSucceed()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();

        trip.Status.Should().Be(TripStatus.InProgress);
        trip.StartTime.Should().NotBeNull();
    }

    [Fact]
    public void Start_FromRequested_ShouldThrow_InvalidTripOperation()
    {
        var trip = CreateTrip();
        var act = () => trip.Start();
        act.Should().Throw<InvalidTripOperationException>();
    }

    [Fact]
    public void Complete_FromInProgress_ShouldSucceed()
    {
        var trip = CreateTrip();
        var vId = Guid.NewGuid();
        var dId = Guid.NewGuid();
        trip.AssignVehicleAndDriver(vId, dId);
        trip.Start();
        trip.Complete();

        trip.Status.Should().Be(TripStatus.Completed);
        trip.EndTime.Should().NotBeNull();
        trip.DistanceKm.Should().NotBeNull();
    }

    [Fact]
    public void Complete_FromAssigned_ShouldThrow_InvalidTripOperation()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        var act = () => trip.Complete();
        act.Should().Throw<InvalidTripOperationException>();
    }

    [Fact]
    public void Complete_ShouldRaise_TripCompletedEvent()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();
        trip.Complete();

        trip.DomainEvents.Should().ContainSingle(e => e is TripCompletedEvent);
    }

    [Fact]
    public void AddLog_ToInProgressTrip_ShouldSucceed()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();
        trip.AddLog(Loc("Mid"), 80);

        trip.Logs.Should().HaveCount(1);
    }

    [Fact]
    public void AddLog_ToCompletedTrip_ShouldThrow_InvalidTripOperation()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();
        trip.Complete();

        var act = () => trip.AddLog(Loc("Late"), 0);
        act.Should().Throw<InvalidTripOperationException>();
    }

    [Fact]
    public void Invoice_FromCompleted_ShouldSucceed()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();
        trip.Complete();
        trip.Invoice(new Money(100m, "USD"));

        trip.Status.Should().Be(TripStatus.Invoiced);
        trip.Cost!.Amount.Should().Be(100m);
    }

    [Fact]
    public void DistanceKm_AfterMultipleLogs_ShouldBeCalculatedFromHaversine()
    {
        var trip = CreateTrip();
        trip.AssignVehicleAndDriver(Guid.NewGuid(), Guid.NewGuid());
        trip.Start();

        // Paris → London approximate GPS path
        trip.AddLog(new Location(48.8566, 2.3522, "Paris"), 120);
        trip.AddLog(new Location(50.9097, 1.4044, "Calais"), 120);
        trip.AddLog(new Location(51.5074, -0.1278, "London"), 120);
        trip.Complete();

        // Should be roughly 340+ km
        trip.DistanceKm.Should().BeGreaterThan(300m);
    }
}