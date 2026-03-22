using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Domain.Entities;
using FleetService.Domain.Enums;
using FleetService.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace FleetService.Tests.Domain;

public sealed class DriverTests
{
    private static Driver CreateAvailableDriver(DateTime? expiry = null)
        => new(Guid.NewGuid(), "John", "Doe",
            new LicenseNumber("LIC123456"),
            expiry ?? DateTime.UtcNow.AddYears(1));

    [Fact]
    public void NewDriver_ShouldHave_AvailableStatus()
    {
        var driver = CreateAvailableDriver();
        driver.Status.Should().Be(DriverStatus.Available);
    }

    [Fact]
    public void AssignVehicle_WithValidLicense_ShouldSucceed()
    {
        var driver = CreateAvailableDriver();
        driver.AssignVehicle(Guid.NewGuid());
        driver.VehicleId.Should().NotBeNull();
    }

    [Fact]
    public void AssignVehicle_WithExpiredLicense_ShouldThrow_LicenseExpired()
    {
        var driver = CreateAvailableDriver(DateTime.UtcNow.AddDays(-1));
        var act = () => driver.AssignVehicle(Guid.NewGuid());
        act.Should().Throw<LicenseExpiredException>();
    }

    [Fact]
    public void AssignVehicle_WhenAlreadyAssigned_ShouldThrow_AlreadyAssigned()
    {
        var driver = CreateAvailableDriver();
        driver.AssignVehicle(Guid.NewGuid());
        var act = () => driver.AssignVehicle(Guid.NewGuid());
        act.Should().Throw<AlreadyAssignedException>();
    }

    [Fact]
    public void SetOnTrip_WhenAvailable_ShouldSucceed()
    {
        var driver = CreateAvailableDriver();
        driver.SetOnTrip();
        driver.Status.Should().Be(DriverStatus.OnTrip);
    }

    [Fact]
    public void SetOnTrip_WhenAlreadyOnTrip_ShouldThrow_DriverNotAvailable()
    {
        var driver = CreateAvailableDriver();
        driver.SetOnTrip();
        var act = () => driver.SetOnTrip();
        act.Should().Throw<DriverNotAvailableException>();
    }

    [Fact]
    public void SetAvailable_FromOnTrip_ShouldSucceed()
    {
        var driver = CreateAvailableDriver();
        driver.SetOnTrip();
        driver.SetAvailable();
        driver.Status.Should().Be(DriverStatus.Available);
    }

    [Fact]
    public void IsLicenseValid_WhenExpired_ShouldReturnFalse()
    {
        var driver = CreateAvailableDriver(DateTime.UtcNow.AddDays(-1));
        driver.IsLicenseValid().Should().BeFalse();
    }
}