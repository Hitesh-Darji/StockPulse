FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["WarehouseHub.sln", "."]
COPY ["src/WarehouseHub.API/WarehouseHub.API.csproj", "src/WarehouseHub.API/"]
COPY ["src/WarehouseHub.Application/WarehouseHub.Application.csproj", "src/WarehouseHub.Application/"]
COPY ["src/WarehouseHub.Domain/WarehouseHub.Domain.csproj", "src/WarehouseHub.Domain/"]
COPY ["src/WarehouseHub.Infrastructure/WarehouseHub.Infrastructure.csproj", "src/WarehouseHub.Infrastructure/"]
COPY ["src/WarehouseHub.Shared/WarehouseHub.Shared.csproj", "src/WarehouseHub.Shared/"]
RUN dotnet restore "src/WarehouseHub.API/WarehouseHub.API.csproj"

COPY . .
RUN dotnet publish "src/WarehouseHub.API/WarehouseHub.API.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "WarehouseHub.API.dll"]
