# ── build stage ─────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj files first — separate layer so restore is cached unless deps change
COPY ["src/CRMPP.Api/CRMPP.Api.csproj",                 "src/CRMPP.Api/"]
COPY ["src/CRMPP.Domain/CRMPP.Domain.csproj",           "src/CRMPP.Domain/"]
COPY ["src/CRMPP.Application/CRMPP.Application.csproj", "src/CRMPP.Application/"]
COPY ["src/CRMPP.Infrastructure/CRMPP.Infrastructure.csproj", "src/CRMPP.Infrastructure/"]
COPY ["src/CRMPP.Services/CRMPP.Services.csproj",       "src/CRMPP.Services/"]

RUN dotnet restore "src/CRMPP.Api/CRMPP.Api.csproj"

# Copy full source and publish
COPY . .
RUN dotnet publish "src/CRMPP.Api/CRMPP.Api.csproj" \
    -c Release -o /app/publish /p:UseAppHost=false

# ── runtime stage ────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CRMPP.Api.dll"]
