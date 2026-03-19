using FleetManagementPlatform.Shared.Domain.ValueObjects;
using TripService.Application.DTOs;
using TripService.Domain.Entities;

namespace TripService.Application.Mapping;

public static class TripMapper
{
	public static TripResponse ToResponse(Trip trip)
		=> new(
			trip.Id,
			trip.VehicleId,
			trip.DriverId,
			new LocationDto(trip.StartLocation.Latitude, trip.StartLocation.Longitude, trip.StartLocation.Address),
			new LocationDto(trip.EndLocation.Latitude, trip.EndLocation.Longitude, trip.EndLocation.Address),
			trip.Status,
			trip.StartTime,
			trip.EndTime,
			trip.DistanceKm,
			trip.Cost?.Amount,
			trip.Cost?.Currency);

	public static TripLogResponse ToLogResponse(TripLog log)
		=> new(
			log.Id,
			log.TripId,
			log.Location.Latitude,
			log.Location.Longitude,
			log.Location.Address,
			log.Timestamp,
			log.Speed);

	public static Location ToLocation(LocationDto dto)
		=> new(dto.Latitude, dto.Longitude, dto.Address);
}