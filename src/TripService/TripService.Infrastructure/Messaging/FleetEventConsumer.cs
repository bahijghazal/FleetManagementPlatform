using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TripService.Domain.Entities;
using TripService.Domain.Repositories;

namespace TripService.Infrastructure.Messaging;

public sealed class FleetEventConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<FleetEventConsumer> _logger;
    private readonly RabbitMqSettings _settings;
    private IConnection? _connection;
    private IModel? _channel;

    public FleetEventConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> options,
        ILogger<FleetEventConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    // Setup RabbitMQ listeners
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _settings.Host,
            Port = _settings.Port,
            UserName = _settings.Username,
            Password = _settings.Password,
            DispatchConsumersAsync = true
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        // Update local cache after consumption.
        // If the exchange already exists with same parameters, nothing happens
        // Else If different parameters RabbitMQ throws an error
        _channel.ExchangeDeclare("fleet_exchange", ExchangeType.Topic, durable: true);
        // Queue name, so it is clear who own a queue and what it should receive
        _channel.QueueDeclare("trip.vehicle_status", durable: true, exclusive: false, autoDelete: false);
        // Deliver every message to fleet_exchange with the named routing key into fleet.vehicle.status_changed
        // will be delivered into the "trip.vehicle_status" queue
        _channel.QueueBind("trip.vehicle_status", "fleet_exchange", "fleet.vehicle.status_changed");

        _channel.QueueDeclare("trip.driver_assigned", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("trip.driver_assigned", "fleet_exchange", "fleet.driver.assigned");

        _channel.QueueDeclare("trip.driver_unassigned", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("trip.driver_unassigned", "fleet_exchange", "fleet.driver.unassigned");

        _channel.QueueDeclare("trip.driver_status", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("trip.driver_status", "fleet_exchange", "fleet.driver.status_changed");

        // Start vehicle status consumer and start listening
        var vehicleConsumer = new AsyncEventingBasicConsumer(_channel);
        vehicleConsumer.Received += HandleVehicleStatusChangedAsync;
        _channel.BasicConsume("trip.vehicle_status", autoAck: false, vehicleConsumer); // autoack false because we will manually ack

        var driverAssignedConsumer = new AsyncEventingBasicConsumer(_channel);
        driverAssignedConsumer.Received += HandleDriverStatusChangedAsync;
        _channel.BasicConsume("trip.driver_status", autoAck: false, driverAssignedConsumer);

        _logger.LogInformation("Trip service RabbitMQ fleet event consumers started");
        return Task.CompletedTask;
    }

    // Launch each time a vehicle status event arrives
    private async Task HandleVehicleStatusChangedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            _logger.LogInformation("Received VehicleStatusChanged: {Json}", json);

            // Deserialize the payload messafe
            var payload = JsonSerializer.Deserialize<VehicleStatusChangedPayload>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (payload is null) { _channel!.BasicNack(ea.DeliveryTag, false, false); return; }

            // Create new dependency injection scope, needed because backgroundservice is a singelton
            // and dbcontext is scoped
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IVehicleCacheRepository>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            // Update or insert vehicle status 
            await repo.UpsertAsync(new VehicleCache
            {
                VehicleId = payload.VehicleId,
                Status = payload.NewStatus,
                Type = string.Empty,
                LastUpdated = payload.OccurredOn
            });
            await uow.SaveChangesAsync(); // UnitOfWork

            _channel!.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing VehicleStatusChanged");
            _channel!.BasicNack(ea.DeliveryTag, false, true);
        }
    }

    // Same as above but for driver, each time a driver status arrive
    private async Task HandleDriverStatusChangedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            _logger.LogInformation("Received DriverStatusChanged: {Json}", json);

            var payload = JsonSerializer.Deserialize<DriverStatusChangedPayload>(json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (payload is null) { _channel!.BasicNack(ea.DeliveryTag, false, false); return; }

            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IDriverCacheRepository>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await repo.UpsertAsync(new DriverCache
            {
                DriverId = payload.DriverId,
                Status = payload.NewStatus,
                LastUpdated = payload.OccurredOn
            });
            await uow.SaveChangesAsync();

            _channel!.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing DriverStatusChanged");
            _channel!.BasicNack(ea.DeliveryTag, false, true);
        }
    }

    // Clean up RabbitMQ resources
    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        base.Dispose();
    }

    // Define shape of incomming events
    private sealed record VehicleStatusChangedPayload(Guid VehicleId, string OldStatus, string NewStatus, DateTime OccurredOn);
    private sealed record DriverStatusChangedPayload(Guid DriverId, string OldStatus, string NewStatus, DateTime OccurredOn);
}