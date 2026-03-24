using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TripService.Application.DTOs;
using TripService.Application.Interfaces;
using TripService.Domain.Enums;

namespace TripService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class TripsController : ControllerBase
{
    private readonly ITripService _tripService;

    public TripsController(ITripService tripService)
        => _tripService = tripService;

    [HttpGet]
    [Authorize(Roles = "Admin,Dispatcher,FleetManager")]
    public async Task<IActionResult> GetFiltered(
        [FromQuery] Guid? driverId,
        [FromQuery] Guid? vehicleId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] TripStatus? status,
        CancellationToken ct)
    {
        var filter = new TripFilterRequest(driverId, vehicleId, from, to, status);
        var result = await _tripService.GetFilteredAsync(filter, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Dispatcher,FleetManager,Driver")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _tripService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> Create([FromBody] CreateTripRequest request, CancellationToken ct)
    {
        var result = await _tripService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignTripRequest request, CancellationToken ct)
    {
        var result = await _tripService.AssignAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct)
    {
        var result = await _tripService.StartAsync(id, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var result = await _tripService.CompleteAsync(id, ct);
        return Ok(result);
    }

    // [HttpPost("{id:guid}/invoice")]
    // [Authorize(Roles = "Admin,Dispatcher")]
    // public async Task<IActionResult> Invoice(Guid id, [FromBody] InvoiceTripRequest request, CancellationToken ct)
    // {
    //     var result = await _tripService.InvoiceAsync(id, request, ct);
    //     return Ok(result);
    // }
    
    [HttpPost("{id:guid}/invoice")]
    [Authorize(Roles = "Admin,Dispatcher")]
    public async Task<IActionResult> Invoice(Guid id, CancellationToken ct)
    {
        var result = await _tripService.InvoiceWithCalculatedCostAsync(id, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/location")]
    [Authorize(Roles = "Admin,Driver")]
    public async Task<IActionResult> RecordLocation(
        Guid id, [FromBody] RecordLocationRequest request, CancellationToken ct)
    {
        var result = await _tripService.RecordLocationAsync(id, request, ct);
        return Ok(result);
    }
}