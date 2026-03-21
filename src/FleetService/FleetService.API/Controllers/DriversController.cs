using FleetService.Application.DTOs;
using FleetService.Application.Interfaces;
using FleetService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class DriversController : ControllerBase
{
    private readonly IDriverService _driverService;

    public DriversController(IDriverService driverService)
        => _driverService = driverService;

    [HttpGet]
    [Authorize(Roles = "Admin,FleetManager,Dispatcher")]
    public async Task<IActionResult> GetAll([FromQuery] DriverStatus? status, CancellationToken ct)
    {
        var result = await _driverService.GetAllAsync(status, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,FleetManager,Dispatcher")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _driverService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Create([FromBody] CreateDriverRequest request, CancellationToken ct)
    {
        var result = await _driverService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDriverRequest request, CancellationToken ct)
    {
        var result = await _driverService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _driverService.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign-vehicle")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> AssignVehicle(
        Guid id,
        [FromBody] AssignVehicleRequest request,
        CancellationToken ct)
    {
        var result = await _driverService.AssignVehicleAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/unassign-vehicle")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> UnassignVehicle(Guid id, CancellationToken ct)
    {
        var result = await _driverService.UnassignVehicleAsync(id, ct);
        return Ok(result);
    }
}