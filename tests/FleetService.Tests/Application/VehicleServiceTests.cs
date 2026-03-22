using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Application.DTOs;
using FleetService.Application.Interfaces;
using FleetService.Application.Services;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.Repositories;
using FleetService.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FleetService.Tests.Application;

public sealed class VehicleServiceTests
{
    private readonly Mock<IVehicleRepository> _vehicleRepoMock = new();
    private readonly Mock<IDriverRepository> _driverRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IEventPublisher> _publisherMock = new();
    private readonly Mock<ILogger<VehicleService>> _loggerMock = new();

    private IVehicleService CreateService() => new VehicleService(
        _vehicleRepoMock.Object,
        _driverRepoMock.Object,
        _uowMock.Object,
        _publisherMock.Object,
        _loggerMock.Object);

    private static Vehicle MakeVehicle(VehicleStatus status = VehicleStatus.Registered)
    {
        var v = new Vehicle(Guid.NewGuid(), new PlateNumber("T1"), "Test Model", 2023, VehicleType.Sedan);
        if (status == VehicleStatus.Active) v.TransitionTo(VehicleStatus.Active);
        return v;
    }

    [Fact]
    public async Task CreateAsync_WithUniquePlate_ShouldReturnResponse()
    {
        _vehicleRepoMock.Setup(r => r.GetByPlateNumberAsync("A1234", default))
            .ReturnsAsync((Vehicle?)null);
        _uowMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var svc = CreateService();
        var result = await svc.CreateAsync(
            new CreateVehicleRequest("A1234", "Toyota", 2022, VehicleType.Sedan));

        result.Should().NotBeNull();
        result.PlateNumber.Should().Be("A1234");
        _vehicleRepoMock.Verify(r => r.AddAsync(It.IsAny<Vehicle>(), default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicatePlate_ShouldThrow_AlreadyAssigned()
    {
        var existing = MakeVehicle();
        _vehicleRepoMock.Setup(r => r.GetByPlateNumberAsync("T1", default))
            .ReturnsAsync(existing);

        var svc = CreateService();
        var act = async () => await svc.CreateAsync(
            new CreateVehicleRequest("T1", "Ford", 2021, VehicleType.Van));

        await act.Should().ThrowAsync<AlreadyAssignedException>();
    }

    [Fact]
    public async Task GetByIdAsync_WhenNotFound_ShouldThrow_VehicleNotFound()
    {
        var id = Guid.NewGuid();
        _vehicleRepoMock.Setup(r => r.GetByIdAsync(id, default)).ReturnsAsync((Vehicle?)null);

        var svc = CreateService();
        var act = async () => await svc.GetByIdAsync(id);

        await act.Should().ThrowAsync<VehicleNotFoundException>();
    }

    [Fact]
    public async Task TransitionStatusAsync_ToActive_ShouldPublishEvent()
    {
        var vehicle = MakeVehicle(VehicleStatus.Registered);
        _vehicleRepoMock.Setup(r => r.GetByIdAsync(vehicle.Id, default)).ReturnsAsync(vehicle);
        _uowMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<object>(), It.IsAny<string>(), default))
            .Returns(Task.CompletedTask);

        var svc = CreateService();
        var result = await svc.TransitionStatusAsync(vehicle.Id,
            new TransitionVehicleStatusRequest(VehicleStatus.Active));

        result.Status.Should().Be(VehicleStatus.Active);
        _publisherMock.Verify(p => p.PublishAsync(
            It.IsAny<object>(), "fleet.vehicle.status_changed", default), Times.Once);
    }

    [Fact]
    public async Task AssignDriverAsync_WhenVehicleNotActive_ShouldThrow_VehicleNotAvailable()
    {
        var vehicle = MakeVehicle(VehicleStatus.Registered); // not Active
        var driver = new Driver(Guid.NewGuid(), "Jane", "Doe",
            new LicenseNumber("LIC999999"), DateTime.UtcNow.AddYears(1));

        _vehicleRepoMock.Setup(r => r.GetByIdAsync(vehicle.Id, default)).ReturnsAsync(vehicle);
        _driverRepoMock.Setup(r => r.GetByIdAsync(driver.Id, default)).ReturnsAsync(driver);

        var svc = CreateService();
        var act = async () => await svc.AssignDriverAsync(vehicle.Id,
            new AssignDriverRequest(driver.Id));

        await act.Should().ThrowAsync<VehicleNotAvailableException>();
    }
}