using FleetManagementPlatform.Shared.Domain.ValueObjects;
using FleetManagementPlatform.Shared.Exceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TripService.Application.DTOs;
using TripService.Application.Interfaces;
using TripService.Application.Services;
using TripService.Domain.Entities;
using TripService.Domain.Enums;
using TripService.Domain.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using Xunit;

namespace TripService.Tests.Application;

public sealed class TripAppServiceTests
{
    private readonly Mock<ITripRepository> _tripRepoMock = new();
    private readonly Mock<IVehicleCacheRepository> _vehicleCacheMock = new();
    private readonly Mock<IDriverCacheRepository> _driverCacheMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IEventPublisher> _publisherMock = new();
    private readonly Mock<ITripTrackingNotifier> _notifierMock = new();
    private readonly Mock<ILogger<TripAppService>> _loggerMock = new();

    private ITripService CreateService() => new TripAppService(
        _tripRepoMock.Object,
        _vehicleCacheMock.Object,
        _driverCacheMock.Object,
        _uowMock.Object,
        _publisherMock.Object,
        _notifierMock.Object,
        BuildCostCalculator(),
        _loggerMock.Object);

    private static Trip CreateAssignedTrip(out Guid vehicleId, out Guid driverId)
    {
        vehicleId = Guid.NewGuid();
        driverId = Guid.NewGuid();
        var trip = new Trip(Guid.NewGuid(),
            new Location(0, 0, "Start"),
            new Location(1, 1, "End"));
        trip.AssignVehicleAndDriver(vehicleId, driverId);
        return trip;
    }
    private static TripCostCalculator BuildCostCalculator()
    {
        var opts = Options.Create(new PricingSettings());
        var strategies = new ICostCalculationStrategy[]
        {
            new BaseRateStrategy(opts),
            new MinimumFareStrategy(opts),
            new PeakHourSurchargeStrategy(opts)
        };
        return new TripCostCalculator(
            strategies,
            opts,
            NullLogger<TripCostCalculator>.Instance);
    }


    [Fact]
    public async Task CreateAsync_ShouldReturnTripInRequestedStatus()
    {
        _uowMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var svc = CreateService();
        var result = await svc.CreateAsync(new CreateTripRequest(
            new LocationDto(0, 0, "Start"),
            new LocationDto(1, 1, "End")));

        result.Status.Should().Be(TripStatus.Requested);
        result.VehicleId.Should().BeNull();
    }

    [Fact]
    public async Task AssignAsync_WhenVehicleNotActive_ShouldThrow_VehicleNotAvailable()
    {
        var vId = Guid.NewGuid();
        var dId = Guid.NewGuid();
        var trip = new Trip(Guid.NewGuid(), new Location(0, 0, "S"), new Location(1, 1, "E"));

        _tripRepoMock.Setup(r => r.GetByIdAsync(trip.Id, default)).ReturnsAsync(trip);
        _vehicleCacheMock.Setup(r => r.GetByIdAsync(vId, default))
            .ReturnsAsync(new VehicleCache { VehicleId = vId, Status = "InMaintenance", Type = "Sedan", LastUpdated = DateTime.UtcNow });

        var svc = CreateService();
        var act = async () => await svc.AssignAsync(trip.Id, new AssignTripRequest(vId, dId));
        await act.Should().ThrowAsync<VehicleNotAvailableException>();
    }

    [Fact]
    public async Task AssignAsync_WhenDriverNotAvailable_ShouldThrow_DriverNotAvailable()
    {
        var vId = Guid.NewGuid();
        var dId = Guid.NewGuid();
        var trip = new Trip(Guid.NewGuid(), new Location(0, 0, "S"), new Location(1, 1, "E"));

        _tripRepoMock.Setup(r => r.GetByIdAsync(trip.Id, default)).ReturnsAsync(trip);
        _vehicleCacheMock.Setup(r => r.GetByIdAsync(vId, default))
            .ReturnsAsync(new VehicleCache { VehicleId = vId, Status = "Active", Type = "Sedan", LastUpdated = DateTime.UtcNow });
        _driverCacheMock.Setup(r => r.GetByIdAsync(dId, default))
            .ReturnsAsync(new DriverCache { DriverId = dId, Status = "OnTrip", LastUpdated = DateTime.UtcNow });

        var svc = CreateService();
        var act = async () => await svc.AssignAsync(trip.Id, new AssignTripRequest(vId, dId));
        await act.Should().ThrowAsync<DriverNotAvailableException>();
    }

    [Fact]
    public async Task StartAsync_ShouldPublishTripStartedEvent()
    {
        var trip = CreateAssignedTrip(out _, out _);
        _tripRepoMock.Setup(r => r.GetByIdAsync(trip.Id, default)).ReturnsAsync(trip);
        _uowMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<object>(), It.IsAny<string>(), default))
            .Returns(Task.CompletedTask);

        var svc = CreateService();
        var result = await svc.StartAsync(trip.Id);

        result.Status.Should().Be(TripStatus.InProgress);
        _publisherMock.Verify(p => p.PublishAsync(
            It.IsAny<object>(), "trip.started", default), Times.Once);
    }

    [Fact]
    public async Task CompleteAsync_ShouldPublishTripCompletedEvent()
    {
        var trip = CreateAssignedTrip(out _, out _);
        trip.Start();

        _tripRepoMock.Setup(r => r.GetByIdWithLogsAsync(trip.Id, default)).ReturnsAsync(trip);
        _uowMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<object>(), It.IsAny<string>(), default))
            .Returns(Task.CompletedTask);

        var svc = CreateService();
        var result = await svc.CompleteAsync(trip.Id);

        result.Status.Should().Be(TripStatus.Completed);
        _publisherMock.Verify(p => p.PublishAsync(
            It.IsAny<object>(), "trip.completed", default), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ShouldThrow_TripNotFound()
    {
        var id = Guid.NewGuid();
        _tripRepoMock.Setup(r => r.GetByIdWithLogsAsync(id, default)).ReturnsAsync((Trip?)null);

        var svc = CreateService();
        var act = async () => await svc.GetByIdAsync(id);
        await act.Should().ThrowAsync<TripNotFoundException>();
    }
}