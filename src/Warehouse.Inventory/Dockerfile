FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props NuGet.Config ./
COPY src/Warehouse.Contracts/Warehouse.Contracts.csproj src/Warehouse.Contracts/
COPY src/Warehouse.Shared/Warehouse.Shared.csproj src/Warehouse.Shared/
COPY src/Warehouse.Inventory/Warehouse.Inventory.csproj src/Warehouse.Inventory/
RUN dotnet restore src/Warehouse.Inventory/Warehouse.Inventory.csproj

COPY src/ src/
RUN dotnet publish src/Warehouse.Inventory/Warehouse.Inventory.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080 8081
ENTRYPOINT ["dotnet", "Warehouse.Inventory.dll"]
