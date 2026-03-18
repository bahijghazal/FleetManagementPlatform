using System.Text;
using System.Text.Json;
using FleetManagementPlatform.Shared.Exceptions;
using FleetService.Application.Interfaces;
using FleetService.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FleetService.Infrastructure.Messaging;

// background service allows background tasks
public sealed class TripCompletedConsumer : BackgroundService
{
// Because consumer follows singelton we cannot call scoped services(DbContext)
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TripCompletedConsumer> _logger;
    private readonly RabbitMqSettings _settings;
    private IConnection? _connection;
    private IModel? _channel;

    public TripCompletedConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> options,
        ILogger<TripCompletedConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory // RabbitMq Configuration
        {
            HostName = _settings.Host,
            Port = _settings.Port,
            UserName = _settings.Username,
            Password = _settings.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
			
		// If the exchange already exists with same parameters, nothing happens
		// Else If different parameters RabbitMQ throws an error
        _channel.ExchangeDeclare("trip_exchange", ExchangeType.Topic, durable: true);
		// Queue name, so it is clear who own a queue and what it should receive
        _channel.QueueDeclare("fleet.trip_completed", durable: true, exclusive: false, autoDelete: false);
        // Deliver every message to trip_exchange with the named routing key into fleet.trip_completed
		_channel.QueueBind("fleet.trip_completed", "trip_exchange", "trip.completed");

        _channel.QueueDeclare("fleet.trip_started", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("fleet.trip_started", "trip_exchange", "trip.started");

        var completedConsumer = new AsyncEventingBasicConsumer(_channel);
        completedConsumer.Received += HandleTripCompletedAsync;
        _channel.BasicConsume("fleet.trip_completed", autoAck: false, completedConsumer);

        var startedConsumer = new AsyncEventingBasicConsumer(_channel); // executes async event when message arrive
        startedConsumer.Received += HandleTripStartedAsync;
        _channel.BasicConsume("fleet.trip_started", autoAck: false, startedConsumer);

        _logger.LogInformation("Fleet service RabbitMQ consumers started");
        return Task.CompletedTask;
    }

    private async Task HandleTripCompletedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray()); // convert bytes to string
            _logger.LogInformation("Received TripCompleted event: {Json}", json);
			// Deserialize the json
            var payload = JsonSerializer.Deserialize<TripCompletedPayload>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (payload is null)
            {
                _channel!.BasicNack(ea.DeliveryTag, false, false); // Tell the compiler that this shouldn't be null since _channel is nullable
                return;
            }

            using var scope = _scopeFactory.CreateScope(); // Create new scope
			// Like error handeling throws an error if the service is not registered
            var vehicleRepo = scope.ServiceProvider.GetRequiredService<IVehicleRepository>();
            var driverRepo = scope.ServiceProvider.GetRequiredService<IDriverRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

			// Get Vehicle by ID
            var vehicle = await vehicleRepo.GetByIdAsync(payload.VehicleId);
            if (vehicle is not null) // if vehicle exist update mileage
            {
                vehicle.UpdateMileage(payload.DistanceKm);
                vehicleRepo.Update(vehicle);
            }

            var driver = await driverRepo.GetByIdAsync(payload.DriverId);
            if (driver is not null) // If driver exists set the driver for available
            {
                driver.SetAvailable();
                driverRepo.Update(driver);
            }

            await unitOfWork.SaveChangesAsync();
            _channel!.BasicAck(ea.DeliveryTag, false); // Increase the counter, and false means only ack this message
            _logger.LogInformation("Processed TripCompleted for Vehicle {VehicleId}", payload.VehicleId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing TripCompleted event");
            _channel!.BasicNack(ea.DeliveryTag, false, true);
        }
    }

    private async Task HandleTripStartedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            _logger.LogInformation("Received TripStarted event: {Json}", json);

            var payload = JsonSerializer.Deserialize<TripStartedPayload>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (payload is null)
            {
                _channel!.BasicNack(ea.DeliveryTag, false, false);
                return;
            }

            using var scope = _scopeFactory.CreateScope();
            var driverRepo = scope.ServiceProvider.GetRequiredService<IDriverRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            var driver = await driverRepo.GetByIdAsync(payload.DriverId);
            if (driver is not null)
            {
                driver.SetOnTrip();
                driverRepo.Update(driver);
                await unitOfWork.SaveChangesAsync();
            }

            _channel!.BasicAck(ea.DeliveryTag, false);
            _logger.LogInformation("Processed TripStarted for Driver {DriverId}", payload.DriverId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing TripStarted event");
            _channel!.BasicNack(ea.DeliveryTag, false, true);
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }

    private sealed record TripCompletedPayload(Guid VehicleId, Guid DriverId, decimal DistanceKm);
    private sealed record TripStartedPayload(Guid VehicleId, Guid DriverId);
}