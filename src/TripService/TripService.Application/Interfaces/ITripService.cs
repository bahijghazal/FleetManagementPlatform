using TripService.Application.DTOs;

namespace TripService.Application.Interfaces;

public interface ITripService
{
	Task<TripResponse> CreateAsync(CreateTripRequest request, CancellationToken ct = default);
	Task<TripResponse> GetByIdAsync(Guid id, CancellationToken ct = default);
	Task<IEnumerable<TripResponse>> GetFilteredAsync(TripFilterRequest filter, CancellationToken ct = default);
	Task<TripResponse> AssignAsync(Guid tripId, AssignTripRequest request, CancellationToken ct = default);
	Task<TripResponse> StartAsync(Guid tripId, CancellationToken ct = default);
	Task<TripResponse> CompleteAsync(Guid tripId, CancellationToken ct = default);
	Task<TripInvoiceResponse> InvoiceWithCalculatedCostAsync(Guid tripId, CancellationToken ct = default);
	// Task<TripResponse> InvoiceAsync(Guid tripId, InvoiceTripRequest request, CancellationToken ct = default);
	Task<TripLogResponse> RecordLocationAsync(Guid tripId, RecordLocationRequest request, CancellationToken ct = default);
}