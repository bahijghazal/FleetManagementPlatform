using FleetService.Application.Interfaces;
using FleetService.Application.Services;
using FleetService.Domain.Repositories;
using FleetService.Infrastructure.Messaging;
using FleetService.Infrastructure.Persistence;
using FleetService.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FleetService.Infrastructure;

// This minimize the program.cs code instead of writing 30+ lines we can only add one
public static class DependencyInjection
{
	// this allows the method to become an extension method 
	//so now any IServiceCollection can use it
	public static IServiceCollection AddInfrastructure( this IServiceCollection services, IConfiguration configuration)
	{
		// EF Core
		services.AddDbContext<FleetDbContext>(options =>
			options.UseNpgsql(configuration.GetConnectionString("FleetDb")));

		// Memory Cache
		services.AddMemoryCache();

		// Repositories & UoW
		services.AddScoped<IVehicleRepository, VehicleRepository>();
		services.AddScoped<IDriverRepository, DriverRepository>();
		services.AddScoped<IUnitOfWork, UnitOfWork>();

		// Application Services
		services.AddScoped<IVehicleService, VehicleService>();
		services.AddScoped<IDriverService, DriverService>();

		// RabbitMQ
		services.Configure<RabbitMqSettings>(configuration.GetSection("RabbitMq"));
		services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
		services.AddHostedService<TripCompletedConsumer>();

		return services;
	}
}