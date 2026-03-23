# Fleet Management Platform
A production-ready microservices platform for managing vehicles, drivers, and trips — built with **ASP.NET Core 8**, **Domain-Driven Design (DDD)**, **Entity Framework Core**, **RabbitMQ**, **SignalR**, and **Keycloak**.

---

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Solution Structure](#solution-structure)
- [Services & Ports](#services--ports)
- [Domain Model](#domain-model)
    - [Vehicle State Machine](#vehicle-state-machine)
    - [Trip Lifecycle](#trip-lifecycle)
    - [Domain Rules](#domain-rules)
- [Prerequisites](#prerequisites)
- [Quick Start (Docker)](#quick-start-docker)
- [Running Services Locally](#running-services-locally)
- [Authentication & Authorization](#authentication--authorization)
- [API Reference](#api-reference)
    - [Fleet Service Endpoints](#fleet-service-endpoints)
    - [Trip Service Endpoints](#trip-service-endpoints)
    - [Real-Time Tracking (SignalR)](#real-time-tracking-signalr)
- [Event-Driven Communication](#event-driven-communication)
- [Running Tests](#running-tests)
- [Health Checks](#health-checks)
- [Configuration Reference](#configuration-reference)
- [Troubleshooting](#troubleshooting)

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         Clients / API Gateway                   │
└───────────────┬─────────────────────────┬───────────────────────┘
                │                         │
                ▼                         ▼
┌──────────────────────┐     ┌───────────────────────────┐
│    Fleet Service     │     │      Trip Service         │
│    :5001             │     │      :5002                │
│                      │     │                           │
│  Vehicles, Drivers   │     │  Trips, GPS Logs,         │
│  Assignments         │     │  SignalR Hub              │
│  State Transitions   │     │  Fleet Cache (read-only)  │
└────────┬─────────────┘     └──────────┬────────────────┘
         │                              │
         │         ┌──────────┐         │
         └────────►│ RabbitMQ │◄────────┘
                   │  :5672   │
                   └──────────┘
         │                              │
         ▼                              ▼
┌─────────────────┐          ┌─────────────────┐
│  PostgreSQL     │          │   PostgreSQL    │
│  fleetdb        │          │   tripdb        │
└─────────────────┘          └─────────────────┘
         │                              │
         └──────────────┬───────────────┘
                        ▼
              ┌───────────────────┐
              │    Keycloak       │
              │   Realm: fleet    │
              │    :8080          │
              └───────────────────┘
```

**Key architectural decisions:**

- **Bounded Contexts** — Fleet Service owns vehicles and drivers; Trip Service owns trips. Neither service queries the other's database directly.
- **Event-Driven Sync** — The Trip Service maintains a local read-only cache of vehicle/driver availability, kept up to date exclusively through RabbitMQ events published by the Fleet Service.
- **DDD Layering** — Each service is structured as Domain → Application → Infrastructure → API. Business rules live entirely in the domain layer.
- **Shared Kernel** — A shared class library provides common base classes, value objects (`Location`, `Money`), domain exceptions, and global error handling middleware.

---

## Solution Structure

```
FleetManagement/
├── src/
│   ├── Shared/
│   │   └── FleetManagement.Shared/
│   │       ├── Domain/
│   │       │   ├── Base/              # Entity, AggregateRoot, ValueObject, IDomainEvent
│   │       │   └── ValueObjects/      # Location (with Haversine), Money
│   │       ├── Exceptions/            # All named domain exceptions
│   │       └── Middleware/            # GlobalExceptionHandlerMiddleware
│   │
│   ├── FleetService/
│   │   ├── FleetService.Domain/       # Vehicle, Driver, value objects, domain events
│   │   ├── FleetService.Application/  # VehicleService, DriverService, DTOs, interfaces
│   │   ├── FleetService.Infrastructure/ # EF Core, RabbitMQ publisher/consumer, caching
│   │   └── FleetService.API/          # Controllers, Program.cs, Dockerfile
│   │
│   └── TripService/
│       ├── TripService.Domain/        # Trip, TripLog, VehicleCache, DriverCache entities
│       ├── TripService.Application/   # TripAppService, DTOs, interfaces
│       ├── TripService.Infrastructure/ # EF Core, RabbitMQ, SignalR hub/notifier, caching
│       └── TripService.API/           # Controllers, Program.cs, Dockerfile
│
├── tests/
│   ├── FleetService.Tests/            # xUnit + Moq — domain & application layer tests
│   └── TripService.Tests/             # xUnit + Moq — domain & application layer tests
│
├── keycloak/
│   └── realm-export.json              # Pre-configured realm, roles, and test users
├── scripts/
│   └── init-multiple-dbs.sh           # Creates fleetdb + tripdb in PostgreSQL on startup
├── docker-compose.yml
└── README.md
```

---

## Services & Ports

| Service            | Local Port | URL                               | Description                  |
|--------------------|------------|-----------------------------------|------------------------------|
| Fleet Service API  | **5001**   | http://localhost:5001             | Vehicles & Drivers           |
| Fleet Swagger      | 5001       | http://localhost:5001/swagger     | Interactive API docs         |
| Fleet Health Check | 5001       | http://localhost:5001/health      | DB + RabbitMQ status         |
| Trip Service API   | **5002**   | http://localhost:5002             | Trips & GPS tracking         |
| Trip Swagger       | 5002       | http://localhost:5002/swagger     | Interactive API docs         |
| Trip Health Check  | 5002       | http://localhost:5002/health      | DB + RabbitMQ status         |
| Trip SignalR Hub   | 5002       | ws://localhost:5002/hubs/tracking | Real-time location updates   |
| Keycloak           | **8080**   | http://localhost:8080             | Identity & auth              |
| RabbitMQ AMQP      | **5672**   | amqp://localhost:5672             | Message broker               |
| RabbitMQ UI        | **15672**  | http://localhost:15672            | Management console           |
| PostgreSQL         | **5432**   | localhost:5432                    | Two databases: fleetdb/tripdb|
 
---
---
## Domain Model

### Vehicle State Machine

Vehicles follow a strict lifecycle. **Direct jumps between non-adjacent states are forbidden** and will throw `InvalidStateTransitionException`.

| Current State   | Event / Condition                          | Next State        |
|-----------------|-------------------------------------------|-------------------|
| Registered      | Activate (all fields populated)           | Active            |
| Active          | Maintenance requested                     | InMaintenance     |
| InMaintenance   | Maintenance completed                     | Active            |
| Active          | No active trip AND driver unassigned      | Decommissioned    |
| InMaintenance   | Decision to retire during maintenance     | Decommissioned    |

> **Decommission Guard**: A vehicle with an assigned driver **cannot** be decommissioned. The domain entity enforces this by throwing `DecommissionGuardException`.

### Trip Lifecycle

```
Requested ──► Assigned ──► InProgress ──► Completed ──► Invoiced
```

Each transition is validated in the `Trip` aggregate. Skipping steps throws `InvalidTripOperationException`.

| Transition              | Who triggers it    | Side effects                                        |
|-------------------------|--------------------|-----------------------------------------------------|
| Requested → Assigned    | Dispatcher/Admin   | Validates vehicle Active + driver Available (cache) |
| Assigned → InProgress   | Dispatcher/Admin   | Sets `StartTime`, publishes `TripStarted` event     |
| InProgress → Completed  | Dispatcher/Admin   | Calculates distance via Haversine, publishes `TripCompleted` |
| Completed → Invoiced    | Dispatcher/Admin   | Sets `Cost` (Money value object)                    |


### Domain Rules

| Rule | Where enforced |
|------|----------------|
| A driver can only be assigned to one vehicle at a time | `Vehicle.AssignDriver()` + `Driver.AssignVehicle()` |
| A vehicle can only have one driver at a time | `Vehicle.AssignDriver()` |
| Driver with expired license cannot be assigned | `Driver.AssignVehicle()` → throws `LicenseExpiredException` |
| Only Active vehicles can be assigned to trips | Trip Service checks local fleet cache |
| Only Available drivers can be assigned to trips | Trip Service checks local fleet cache |
| Vehicle with active trip cannot be decommissioned | `Vehicle.TransitionTo()` → throws `DecommissionGuardException` |
| GPS logs can only be added to InProgress trips | `Trip.AddLog()` → throws `InvalidTripOperationException` |
| Trip distance is calculated from accumulated GPS logs (Haversine formula) | `Trip.Complete()` |
 
---

## Prerequisites

| Tool | Minimum Version | Notes |
|------|----------------|-------|
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | 24.x | Required for the one-command setup |
| [Docker Compose](https://docs.docker.com/compose/) | v2.x | Bundled with Docker Desktop |
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | **8.0** | Only required for local development or running tests |
| [Git](https://git-scm.com/) | Any | For cloning the repository |
 
---

## Quick Start (Docker)

> **The entire platform — both services, PostgreSQL, RabbitMQ, and Keycloak — starts with a single command.**

### 1. Clone the repository

```bash
git clone https://github.com/bahijghazal/fleet-management-platform.git
cd fleet-management-platform
```

### 2. Start all services

```bash
docker-compose up --build
```

First-time startup takes 2–4 minutes while Docker builds the images and Keycloak imports the realm. On subsequent runs, drop `--build` for a faster start:

```bash
docker-compose up
```

To run in the background:

```bash
docker-compose up -d
```

### 3. Verify everything is running

```bash
# Fleet Service health
curl http://localhost:5001/health
 
# Trip Service health
curl http://localhost:5002/health
```

Both should return `{"status":"Healthy"}`.

### 4. Open Swagger

- Fleet Service: http://localhost:5001/swagger
- Trip Service: http://localhost:5002/swagger

### 5. Get an auth token

```bash
curl -s -X POST \
  http://localhost:8080/realms/fleet/protocol/openid-connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=fleet-service&username=admin_user&password=admin123&grant_type=password" \
  | jq -r '.access_token'
```

Copy the token and paste it into the Swagger **Authorize** dialog (`Bearer <token>`).

### 6. Shut down

```bash
docker-compose down
 
# To also wipe database volumes (full reset):
docker-compose down -v
```
 
---

## Running Services Locally

Use this approach for active development with hot-reload.

### 1. Start infrastructure only

```bash
docker-compose up postgres rabbitmq keycloak -d
```

Wait ~30 seconds for Keycloak to finish importing the realm.

### 2. Run Fleet Service

```bash
cd src/FleetService/FleetService.API
 
# Override connection strings for local infrastructure
dotnet run --environment Development \
  --ConnectionStrings:FleetDb "Host=localhost;Port=5432;Database=fleetdb;Username=postgres;Password=postgres" \
  --RabbitMq:Host localhost \
  --Keycloak:Authority "http://localhost:8080/realms/fleet"
```

The Fleet Service will be available at http://localhost:5001.

### 3. Run Trip Service

Open a new terminal:

```bash
cd src/TripService/TripService.API
 
dotnet run --environment Development \
  --ConnectionStrings:TripDb "Host=localhost;Port=5432;Database=tripdb;Username=postgres;Password=postgres" \
  --RabbitMq:Host localhost \
  --Keycloak:Authority "http://localhost:8080/realms/fleet"
```

The Trip Service will be available at http://localhost:5002.

> **Database migrations** are applied automatically on startup via `db.Database.Migrate()` in `Program.cs`. No manual migration steps are needed.
 
---

## Authentication & Authorization

Both services share a single **Keycloak realm** (`fleet`). JWT tokens are issued by Keycloak and validated independently by each service.

### Test users (pre-seeded)

| Username        | Password      | Role           | Capabilities |
|-----------------|---------------|----------------|--------------|
| `admin_user`    | `admin123`    | **Admin**      | Full access to both services |
| `fleet_manager` | `fleet123`    | **FleetManager** | Manage vehicles & drivers; no trip management |
| `dispatcher`    | `dispatch123` | **Dispatcher** | Create/assign trips; read-only fleet data |
| `driver_user`   | `driver123`   | **Driver**     | View own trips; post GPS updates on active trips |

### Getting a token

```bash
# Replace USERNAME, PASSWORD, and CLIENT_ID as needed
curl -s -X POST \
  http://localhost:8080/realms/fleet/protocol/openid-connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "client_id=fleet-service&username=fleet_manager&password=fleet123&grant_type=password"
```

### Role-to-endpoint mapping

| Endpoint category                    | Admin | FleetManager | Dispatcher | Driver |
|-------------------------------------|:-----:|:------------:|:----------:|:------:|
| GET /api/vehicles                   | Yes   | Yes          | Yes        | No     |
| POST /api/vehicles                  | Yes   | Yes          | No         | No     |
| DELETE /api/vehicles/:id            | Yes   | No           | No         | No     |
| POST /api/vehicles/:id/status       | Yes   | Yes          | No         | No     |
| POST /api/vehicles/:id/assign-driver| Yes   | Yes          | No         | No     |
| GET /api/drivers                    | Yes   | Yes          | Yes        | No     |
| GET /api/trips                      | Yes   | Yes          | Yes        | No     |
| POST /api/trips                     | Yes   | No           | Yes        | No     |
| POST /api/trips/:id/assign          | Yes   | No           | Yes        | No     |
| POST /api/trips/:id/start           | Yes   | No           | Yes        | No     |
| POST /api/trips/:id/complete        | Yes   | No           | Yes        | No     |
| POST /api/trips/:id/location        | Yes   | No           | No         | Yes    |
| SignalR subscribe to trip           | Yes   | Yes          | Yes        | No     |

## API Reference

### Fleet Service Endpoints

#### Vehicles

| Method   | Path                                    | Description                          |
|----------|-----------------------------------------|--------------------------------------|
| `GET`    | `/api/vehicles`                         | List all vehicles (filterable by `?status=` and `?type=`) |
| `GET`    | `/api/vehicles/{id}`                    | Get vehicle by ID                    |
| `POST`   | `/api/vehicles`                         | Create a new vehicle                 |
| `PUT`    | `/api/vehicles/{id}`                    | Update vehicle details               |
| `DELETE` | `/api/vehicles/{id}`                    | Delete a vehicle                     |
| `POST`   | `/api/vehicles/{id}/status`             | Transition vehicle status            |
| `POST`   | `/api/vehicles/{id}/assign-driver`      | Assign a driver to the vehicle       |
| `POST`   | `/api/vehicles/{id}/unassign-driver`    | Remove driver assignment             |

**Create vehicle example:**

```bash
curl -X POST http://localhost:5001/api/vehicles \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "plateNumber": "Z1234",
    "model": "Toyota Camry",
    "year": 2022,
    "type": "Sedan"
  }'
```

**Transition status example:**

```bash
curl -X POST http://localhost:5001/api/vehicles/{id}/status \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{ "newStatus": "Active" }'
```

Valid `type` values: `Sedan`, `SUV`, `Truck`, `Van`  
Valid `status` values: `Registered`, `Active`, `InMaintenance`, `Decommissioned`

#### Drivers

| Method   | Path                                    | Description                          |
|----------|-----------------------------------------|--------------------------------------|
| `GET`    | `/api/drivers`                          | List all drivers (filterable by `?status=`) |
| `GET`    | `/api/drivers/{id}`                     | Get driver by ID                     |
| `POST`   | `/api/drivers`                          | Create a new driver                  |
| `PUT`    | `/api/drivers/{id}`                     | Update driver details                |
| `DELETE` | `/api/drivers/{id}`                     | Delete a driver                      |
| `POST`   | `/api/drivers/{id}/assign-vehicle`      | Assign driver to a vehicle           |
| `POST`   | `/api/drivers/{id}/unassign-vehicle`    | Remove vehicle assignment            |

**Create driver example:**

```bash
curl -X POST http://localhost:5001/api/drivers \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Fake",
    "lastName": "Name",
    "licenseNumber": "LIC123456",
    "licenseExpiry": "2026-12-31T00:00:00Z"
  }'
```
 
---

### Trip Service Endpoints

| Method   | Path                          | Description                                         |
|----------|-------------------------------|-----------------------------------------------------|
| `GET`    | `/api/trips`                  | Filter trips (`?driverId=`, `?vehicleId=`, `?from=`, `?to=`, `?status=`) |
| `GET`    | `/api/trips/{id}`             | Get trip with GPS logs                              |
| `POST`   | `/api/trips`                  | Create a trip request                               |
| `POST`   | `/api/trips/{id}/assign`      | Assign vehicle and driver                           |
| `POST`   | `/api/trips/{id}/start`       | Start the trip                                      |
| `POST`   | `/api/trips/{id}/complete`    | Complete the trip (calculates distance)             |
| `POST`   | `/api/trips/{id}/invoice`     | Invoice the completed trip                          |
| `POST`   | `/api/trips/{id}/location`    | Record a GPS location log (Driver only)             |

**Create trip example:**

```bash
curl -X POST http://localhost:5002/api/trips \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "startLocation": { "latitude": 33.8938, "longitude": 35.5018, "address": "Beirut, Lebanon" },
    "endLocation":   { "latitude": 33.7102, "longitude": 35.4803, "address": "Sidon, Lebanon" }
  }'
```

**Record GPS location (Driver):**

```bash
curl -X POST http://localhost:5002/api/trips/{id}/location \
  -H "Authorization: Bearer $DRIVER_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "latitude": 33.80,
    "longitude": 35.49,
    "address": "Highway 51",
    "speedKmh": 95.5
  }'
```
 
---

### Real-Time Tracking (SignalR)

The Trip Service exposes a SignalR hub at `ws://localhost:5002/hubs/tracking`.

**Authentication:** Pass the JWT token as a query string parameter:
```
ws://localhost:5002/hubs/tracking?access_token=<JWT>
```

**JavaScript client example:**

```javascript
import * as signalR from "@microsoft/signalr";
 
const connection = new signalR.HubConnectionBuilder()
  .withUrl("http://localhost:5002/hubs/tracking", {
    accessTokenFactory: () => yourJwtToken
  })
  .withAutomaticReconnect()
  .build();
 
// Subscribe to a specific trip (Dispatcher/Admin/FleetManager only)
await connection.start();
await connection.invoke("SubscribeToTrip", tripId);
 
// Receive live location updates
connection.on("LocationUpdate", (data) => {
  console.log(`Trip ${data.tripId}: lat=${data.latitude}, lng=${data.longitude}, speed=${data.speed}`);
});
```

**Hub methods:**

| Method                  | Roles Allowed                    | Description                    |
|-------------------------|----------------------------------|--------------------------------|
| `SubscribeToTrip(id)`   | Admin, Dispatcher, FleetManager  | Join the trip's update group   |
| `UnsubscribeFromTrip(id)` | Any authenticated              | Leave the trip's update group  |

**Server-to-client event:**

| Event            | Payload fields                                                |
|------------------|---------------------------------------------------------------|
| `LocationUpdate` | `tripId`, `latitude`, `longitude`, `address`, `speed`, `timestamp` |
 
---

## Event-Driven Communication

Services communicate asynchronously through **RabbitMQ topic exchanges**. Neither service ever calls the other's HTTP API or touches the other's database.

### Fleet Exchange (`fleet_exchange`)

Events published by the **Fleet Service**:

| Routing Key                   | Payload                                          | Consumed By   |
|-------------------------------|--------------------------------------------------|---------------|
| `fleet.vehicle.status_changed`| `vehicleId`, `oldStatus`, `newStatus`, `occurredOn` | Trip Service  |
| `fleet.driver.assigned`       | `vehicleId`, `driverId`, `occurredOn`            | Trip Service  |
| `fleet.driver.unassigned`     | `vehicleId`, `driverId`, `occurredOn`            | Trip Service  |
| `fleet.driver.status_changed` | `driverId`, `oldStatus`, `newStatus`, `occurredOn` | Trip Service |

### Trip Exchange (`trip_exchange`)

Events published by the **Trip Service**:

| Routing Key      | Payload                                                   | Consumed By    |
|------------------|-----------------------------------------------------------|----------------|
| `trip.started`   | `tripId`, `vehicleId`, `driverId`, `occurredOn`           | Fleet Service  |
| `trip.completed` | `tripId`, `vehicleId`, `driverId`, `distanceKm`, `occurredOn` | Fleet Service |

### How the Trip Service maintains fleet availability

```
Fleet Service
    │  (vehicle transitions to Active)
    │── publishes ──► fleet.vehicle.status_changed
                              │
                              ▼
                      Trip Service Consumer
                              │
                              ▼
                      VehicleCache table (tripdb)
                      { vehicleId, status: "Active", ... }
                              │
                              ▼
                      TripAppService.AssignAsync()
                      validates against local cache
```

View live message flow at: http://localhost:15672 (user: `guest` / `guest`)
 
---

## Running Tests

Tests are written with **xUnit**, **Moq**, and **FluentAssertions**. They target domain behavior and application orchestration — not HTTP endpoints.

### Run all tests

```bash
dotnet test
```

### Run by project

```bash
# Fleet Service tests (state machine, assignment rules, application service)
dotnet test tests/FleetService.Tests/
 
# Trip Service tests (trip lifecycle, GPS distance, event publishing)
dotnet test tests/TripService.Tests/
```

### Run with detailed output

```bash
dotnet test --logger "console;verbosity=detailed"
```

### Key test coverage

| Test class | What it verifies |
|---|---|
| `VehicleStateMachineTests` | All valid transitions, all invalid transitions throw `InvalidStateTransitionException`, decommission guard with assigned driver |
| `VehicleAssignmentTests` | Assign/unassign driver, double-assign guard, mileage update |
| `DriverTests` | License expiry enforcement, OnTrip/Available transitions, double-assign guard |
| `VehicleServiceTests` | Duplicate plate rejection, not-found handling, event publishing on status change, assignment validation |
| `TripLifecycleTests` | Full trip flow, all invalid transitions, GPS log constraints, Haversine distance calculation |
| `TripAppServiceTests` | Cache-based vehicle/driver availability validation, event publishing on start/complete |
 
---

## Health Checks

Both services expose `/health` which checks:

- **PostgreSQL connectivity** — verifies the service can reach and query its database
- **RabbitMQ connectivity** — verifies the message broker connection is alive

```bash
# Fleet Service
curl http://localhost:5001/health
 
# Trip Service
curl http://localhost:5002/health
```

Example healthy response:

```json
{
  "status": "Healthy",
  "entries": {
    "postgresql": { "status": "Healthy", "duration": "00:00:00.012" },
    "rabbitmq":   { "status": "Healthy", "duration": "00:00:00.004" }
  }
}
```
 
---

## Configuration Reference

All settings can be overridden via environment variables using double-underscore (`__`) as the section separator.

### Fleet Service (`appsettings.json`)

```json
{
  "ConnectionStrings": {
    "FleetDb": "Host=postgres;Port=5432;Database=fleetdb;Username=postgres;Password=postgres"
  },
  "RabbitMq": {
    "Host": "rabbitmq",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest",
    "ExchangeName": "fleet_exchange",
    "Uri": "amqp://guest:guest@rabbitmq:5672"
  },
  "Keycloak": {
    "Authority": "http://keycloak:8080/realms/fleet",
    "Audience": "fleet-service"
  }
}
```

### Trip Service (`appsettings.json`)

```json
{
  "ConnectionStrings": {
    "TripDb": "Host=postgres;Port=5432;Database=tripdb;Username=postgres;Password=postgres"
  },
  "RabbitMq": {
    "Host": "rabbitmq",
    "Port": 5672,
    "Username": "guest",
    "Password": "guest",
    "ExchangeName": "trip_exchange",
    "Uri": "amqp://guest:guest@rabbitmq:5672"
  },
  "Keycloak": {
    "Authority": "http://keycloak:8080/realms/fleet",
    "Audience": "trip-service"
  }
}
```

### Docker Compose environment variable overrides

```bash
# Example: change PostgreSQL password
POSTGRES_PASSWORD=mysecurepassword docker-compose up
```
 
---

## Troubleshooting

### Services fail to start — "Connection refused" for RabbitMQ or PostgreSQL

Docker Compose uses health checks with `depends_on` to sequence startup, but on slow machines the services may start before infrastructure is fully ready. Fix:

```bash
docker-compose down
docker-compose up
```

If the problem persists, manually wait for health checks to pass:

```bash
docker-compose up postgres rabbitmq keycloak
# Wait until all show "healthy" in: docker-compose ps
docker-compose up fleet-service trip-service
```

### Keycloak "realm not found" error on first start

Keycloak needs ~30–60 seconds to import the realm on first boot. The service containers have health-check dependencies, but if you started things manually, simply wait and retry.

### Token validation fails — "Issuer mismatch"

This happens when services running locally try to validate tokens issued by Keycloak running in Docker (different hostname). Set the `Keycloak:Authority` override to match your token issuer:

```bash
# For local runs against Dockerized Keycloak:
--Keycloak:Authority "http://localhost:8080/realms/fleet"
```

### EF Core migration errors on startup

If a migration fails due to a schema conflict, reset the database:

```bash
docker-compose down -v   # deletes postgres_data volume
docker-compose up
```

### RabbitMQ management UI shows no exchanges

The exchanges (`fleet_exchange`, `trip_exchange`) are declared lazily on first service startup. Start both services and the exchanges will appear automatically.

### "Plate number format invalid" error

`PlateNumber` is validated against the regex `^[A-Z]\d{1,6}$`. Valid examples: `A1234`, `Z73569`, `A112`. Invalid: `ABC1234`, `abc-1234` (lowercase).
 
---

## Tech Stack

| Concern | Technology |
|---|---|
| Web framework | ASP.NET Core 8 |
| ORM | Entity Framework Core 8 + Npgsql |
| Database | PostgreSQL 16 |
| Messaging | RabbitMQ 3.13 |
| Real-time | ASP.NET Core SignalR |
| Auth/Identity | Keycloak 24 (JWT / OpenID Connect) |
| Logging | Serilog with correlation ID enrichment |
| Caching | In-memory (IMemoryCache) |
| Testing | xUnit + Moq + FluentAssertions |
| Containerization | Docker + Docker Compose |
| API docs | Swagger / OpenAPI (Swashbuckle) |
 