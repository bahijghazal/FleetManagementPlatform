FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Shared/FleetManagementPlatform.Shared/FleetManagementPlatform.Shared.csproj", "src/Shared/FleetManagementPlatform.Shared/"]
COPY ["src/TripService/TripService.Domain/TripService.Domain.csproj", "src/TripService/TripService.Domain/"]
COPY ["src/TripService/TripService.Application/TripService.Application.csproj", "src/TripService/TripService.Application/"]
COPY ["src/TripService/TripService.Infrastructure/TripService.Infrastructure.csproj", "src/TripService/TripService.Infrastructure/"]
COPY ["src/TripService/TripService.API/TripService.API.csproj", "src/TripService/TripService.API/"]

RUN dotnet restore "src/TripService/TripService.API/TripService.API.csproj"

COPY . .

RUN dotnet build "src/TripService/TripService.API/TripService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/TripService/TripService.API/TripService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TripService.API.dll"]