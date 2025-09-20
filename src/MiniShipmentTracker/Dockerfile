FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["MiniShipmentTracker.csproj", "."]
RUN dotnet restore "MiniShipmentTracker.csproj"
COPY . .
RUN dotnet publish "MiniShipmentTracker.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MiniShipmentTracker.dll"]