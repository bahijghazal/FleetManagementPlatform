using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TripService.Application.Interfaces;
using TripService.Application.Pricing;
using TripService.Application.Pricing.Strategies;
using TripService.Application.Services;
using TripService.Domain.Repositories;
using TripService.Infrastructure.Hubs;
using TripService.Infrastructure.Messaging;
using TripService.Infrastructure.Persistence;
using TripService.Infrastructure.Repositories;

namespace TripService.Infrastructure;

// To minimize program.cs and allow easy editing over small files
public static class DependencyInjection
{
	public static IServiceCollection AddInfrastructure(
		this IServiceCollection services, IConfiguration configuration)
	{
		services.AddDbContext<TripDbContext>(options =>
			options.UseNpgsql(configuration.GetConnectionString("TripDb")));

		services.AddMemoryCache();

		services.AddScoped<ITripRepository, TripRepository>();
		services.AddScoped<IVehicleCacheRepository, VehicleCacheRepository>();
		services.AddScoped<IDriverCacheRepository, DriverCacheRepository>();
		services.AddScoped<IUnitOfWork, UnitOfWork>();
		
		services.Configure<PricingSettings>(
			configuration.GetSection(PricingSettings.SectionName));
		
		services.AddScoped<ICostCalculationStrategy, BaseRateStrategy>();
		services.AddScoped<ICostCalculationStrategy, MinimumFareStrategy>();
		services.AddScoped<ICostCalculationStrategy, PeakHourSurchargeStrategy>();
		
		services.AddScoped<TripCostCalculator>();
		

		services.AddScoped<ITripService, TripAppService>();

		services.Configure<RabbitMqSettings>(configuration.GetSection("RabbitMq"));
		services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
		services.AddHostedService<FleetEventConsumer>();

		services.AddScoped<ITripTrackingNotifier, TripTrackingNotifier>();

		return services;
	}
}