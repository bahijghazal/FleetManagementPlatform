using FleetService.Application.DTOs;
using FleetService.Application.Interfaces;
using FleetService.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class VehiclesController : ControllerBase
{
    private readonly IVehicleService _vehicleService;

    public VehiclesController(IVehicleService vehicleService)
        => _vehicleService = vehicleService;

    [HttpGet]
    [Authorize(Roles = "Admin,FleetManager,Dispatcher")]
    public async Task<IActionResult> GetAll(
        [FromQuery] VehicleStatus? status,
        [FromQuery] VehicleType? type,
        CancellationToken ct)
    {
        var result = await _vehicleService.GetAllAsync(status, type, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,FleetManager,Dispatcher")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _vehicleService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Create([FromBody] CreateVehicleRequest request, CancellationToken ct)
    {
        var result = await _vehicleService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateVehicleRequest request, CancellationToken ct)
    {
        var result = await _vehicleService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _vehicleService.DeleteAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/status")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> TransitionStatus(
        Guid id,
        [FromBody] TransitionVehicleStatusRequest request,
        CancellationToken ct)
    {
        var result = await _vehicleService.TransitionStatusAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/assign-driver")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> AssignDriver(
        Guid id,
        [FromBody] AssignDriverRequest request,
        CancellationToken ct)
    {
        var result = await _vehicleService.AssignDriverAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/unassign-driver")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> UnassignDriver(Guid id, CancellationToken ct)
    {
        var result = await _vehicleService.UnassignDriverAsync(id, ct);
        return Ok(result);
    }
}