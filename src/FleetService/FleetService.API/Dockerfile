FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Shared/FleetManagementPlatform.Shared/FleetManagementPlatform.Shared.csproj", "src/Shared/FleetManagementPlatform.Shared/"]
COPY ["src/FleetService/FleetService.Domain/FleetService.Domain.csproj", "src/FleetService/FleetService.Domain/"]
COPY ["src/FleetService/FleetService.Application/FleetService.Application.csproj", "src/FleetService/FleetService.Application/"]
COPY ["src/FleetService/FleetService.Infrastructure/FleetService.Infrastructure.csproj", "src/FleetService/FleetService.Infrastructure/"]
COPY ["src/FleetService/FleetService.API/FleetService.API.csproj", "src/FleetService/FleetService.API/"]

RUN dotnet restore "src/FleetService/FleetService.API/FleetService.API.csproj"

COPY . .

RUN dotnet build "src/FleetService/FleetService.API/FleetService.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "src/FleetService/FleetService.API/FleetService.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FleetService.API.dll"]