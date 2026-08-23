FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props NuGet.Config ./
COPY src/EventBus/EventBus.csproj src/EventBus/
COPY src/EventBusKafka/EventBusKafka.csproj src/EventBusKafka/
COPY src/IntegrationEventLogEF/IntegrationEventLogEF.csproj src/IntegrationEventLogEF/
COPY src/Warehouse.ServiceDefaults/Warehouse.ServiceDefaults.csproj src/Warehouse.ServiceDefaults/
COPY src/Orders.Domain/Orders.Domain.csproj src/Orders.Domain/
COPY src/Orders.Infrastructure/Orders.Infrastructure.csproj src/Orders.Infrastructure/
COPY src/Orders.API/Orders.API.csproj src/Orders.API/
COPY src/Inventory.API/Proto/ src/Inventory.API/Proto/
RUN dotnet restore src/Orders.API/Orders.API.csproj

COPY src/ src/
RUN dotnet publish src/Orders.API/Orders.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Orders.API.dll"]
