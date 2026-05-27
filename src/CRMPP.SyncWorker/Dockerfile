# ── build stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/CRMPP.SyncWorker/CRMPP.SyncWorker.csproj",       "src/CRMPP.SyncWorker/"]
COPY ["src/CRMPP.Domain/CRMPP.Domain.csproj",               "src/CRMPP.Domain/"]
COPY ["src/CRMPP.Application/CRMPP.Application.csproj",     "src/CRMPP.Application/"]
COPY ["src/CRMPP.Infrastructure/CRMPP.Infrastructure.csproj","src/CRMPP.Infrastructure/"]
COPY ["src/CRMPP.Services/CRMPP.Services.csproj",           "src/CRMPP.Services/"]

RUN dotnet restore "src/CRMPP.SyncWorker/CRMPP.SyncWorker.csproj"

COPY . .
RUN dotnet publish "src/CRMPP.SyncWorker/CRMPP.SyncWorker.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false

# ── runtime stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CRMPP.SyncWorker.dll"]
