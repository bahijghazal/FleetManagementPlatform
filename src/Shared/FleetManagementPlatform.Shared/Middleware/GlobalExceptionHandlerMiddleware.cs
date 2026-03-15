using System.Net;
using System.Text.Json;
using FleetManagementPlatform.Shared.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FleetManagementPlatform.Shared.Middleware;

public sealed class GlobalExceptionHandlerMiddleware
{
	private readonly RequestDelegate _next;
	private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

	public GlobalExceptionHandlerMiddleware(
		RequestDelegate next,
		ILogger<GlobalExceptionHandlerMiddleware> logger
	)
	{
		_next = next;
		_logger = logger;
	}

	public async Task InvokeAsync(HttpContext context)
	{
		try
		{
			await _next(context);
		}
		catch (Exception e)
		{
			await HandleExceptionAsync(context, e);
		}
	}
	
	    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.TraceIdentifier;
        // To Trace requests in logs
        _logger.LogError(exception,
            "Unhandled exception. CorrelationId: {CorrelationId}. Path: {Path}",
            correlationId, context.Request.Path);

        var (statusCode, code, message) = exception switch
        {
            VehicleNotFoundException e      => (HttpStatusCode.NotFound,       e.Code, e.Message),
            DriverNotFoundException e       => (HttpStatusCode.NotFound,       e.Code, e.Message),
            TripNotFoundException e         => (HttpStatusCode.NotFound,       e.Code, e.Message),
            VehicleNotAvailableException e  => (HttpStatusCode.Conflict,       e.Code, e.Message),
            DriverNotAvailableException e   => (HttpStatusCode.Conflict,       e.Code, e.Message),
            InvalidStateTransitionException e=> (HttpStatusCode.UnprocessableEntity, e.Code, e.Message),
            LicenseExpiredException e       => (HttpStatusCode.Conflict,       e.Code, e.Message),
            AlreadyAssignedException e      => (HttpStatusCode.Conflict,       e.Code, e.Message),
            DecommissionGuardException e    => (HttpStatusCode.Conflict,       e.Code, e.Message),
            InvalidTripOperationException e => (HttpStatusCode.UnprocessableEntity, e.Code, e.Message),
            DomainException e              => (HttpStatusCode.BadRequest,      e.Code, e.Message),
            ArgumentException e            => (HttpStatusCode.BadRequest,      "ARGUMENT_ERROR", e.Message),
            _                              => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR",
                                               "An unexpected error occurred.")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            code,
            message,
            correlationId,
            timestamp = DateTime.UtcNow
        };
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        await context.Response.WriteAsync(json);
    }
}