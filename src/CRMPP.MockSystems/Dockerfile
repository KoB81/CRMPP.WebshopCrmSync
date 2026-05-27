# ── build stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app

COPY ["CRMPP.MockSystems.csproj", "./"]
RUN dotnet restore

COPY . .
RUN dotnet publish "CRMPP.MockSystems.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false

# ── runtime stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CRMPP.MockSystems.dll"]
