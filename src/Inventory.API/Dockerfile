FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props NuGet.Config ./
COPY src/EventBus/EventBus.csproj src/EventBus/
COPY src/EventBusKafka/EventBusKafka.csproj src/EventBusKafka/
COPY src/Warehouse.Contracts/Warehouse.Contracts.csproj src/Warehouse.Contracts/
COPY src/Warehouse.ServiceDefaults/Warehouse.ServiceDefaults.csproj src/Warehouse.ServiceDefaults/
COPY src/Inventory.API/Inventory.API.csproj src/Inventory.API/
RUN dotnet restore src/Inventory.API/Inventory.API.csproj

COPY src/ src/
RUN dotnet publish src/Inventory.API/Inventory.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080 8081
ENTRYPOINT ["dotnet", "Inventory.API.dll"]
