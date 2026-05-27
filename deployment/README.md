# CRMPP — Deployment Guide

This document covers all deployment options for the CRMPP operational platform: local development, VPS (Docker Compose + Caddy), Railway, and Render.

---

## Table of Contents

- [Local Development](#local-development)
- [Database Schema](#database-schema)
- [VPS Deployment (Docker Compose + Caddy)](#vps-deployment)
- [Railway Deployment](#railway-deployment)
- [Render Deployment](#render-deployment)
- [Environment Variables Reference](#environment-variables-reference)
- [Security Checklist](#security-checklist)

---

## Local Development

### Prerequisites
- Docker Desktop (or Docker Engine + Compose v2)
- .NET 9 SDK (for running without Docker)
- Node.js 20+ (for dashboard without Docker)

### Start with Docker Compose

```bash
# 1. Copy and configure environment
cp .env.example .env
# Edit .env — the defaults work for local dev without changes

# 2. Build and start all services
docker compose up --build

# Services will be available at:
#   API + Swagger:   http://localhost:5000/swagger
#   Mock Systems:    http://localhost:5100/swagger
#   Dashboard:       http://localhost:3000
#   PostgreSQL:      localhost:5432
#   API health:      http://localhost:5000/health
```

### Start services individually (no Docker)

```bash
# Start only PostgreSQL via Docker
docker compose up postgres -d

# Terminal 1 — Mock Systems (webshop + CRM simulation)
cd src/CRMPP.MockSystems && dotnet run

# Terminal 2 — API
cd src/CRMPP.Api && dotnet run

# Terminal 3 — Sync Worker
cd src/CRMPP.SyncWorker && dotnet run

# Terminal 4 — Dashboard
cd dashboard/crmpp-dashboard
npm install
npm run dev
```

### Verify everything is working

```bash
curl http://localhost:5000/health
# → {"status":"healthy","database":"connected","timestamp":"..."}

curl http://localhost:5100/health
# → {"status":"healthy","service":"mock-systems","timestamp":"..."}
```

---

## Database Schema

The schema is created automatically by `db/init.sql` when the PostgreSQL container boots for the first time (Docker Compose only).

For non-Docker deployments, apply the schema manually:

```bash
psql -h your-db-host -U crmpp -d crmpp_operational < db/init.sql
```

### EF Core Migrations (optional, for future schema changes)

The project is set up to support EF Core migrations as an alternative to manual SQL.
To generate the initial migration:

```bash
cd src/CRMPP.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../CRMPP.Api
dotnet ef database update --startup-project ../CRMPP.Api
```

To apply migrations automatically on API startup, set:
```
ApplyMigrationsOnStartup=true
```
in the API environment. Only enable this after migrations have been generated.

---

## VPS Deployment

### Prerequisites

- Ubuntu 22.04 or Debian 12 VPS (1 vCPU, 2 GB RAM minimum)
- Domain name with A record pointing to the server
- Docker Engine + Compose v2

### Install Docker

```bash
curl -fsSL https://get.docker.com | sh
sudo usermod -aG docker $USER
# Log out and back in
docker compose version  # Should show v2.x
```

### Deploy

```bash
# 1. Clone the repository
git clone https://github.com/yourorg/crmpp.git
cd crmpp

# 2. Configure environment
cp .env.example .env
nano .env
# Set: POSTGRES_PASSWORD, API_PUBLIC_URL, DASHBOARD_URL

# 3. Edit Caddy config for your domain
nano deployment/Caddyfile
# Replace yourdomain.com with your actual domain

# 4. Start services
docker compose -f docker-compose.prod.yml up -d --build

# 5. Check status
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs crmpp-api --tail=50
```

### Verify

```bash
# API health (via Caddy)
curl https://api.yourdomain.com/health

# Dashboard
open https://dashboard.yourdomain.com
```

### Set up daily backups

```bash
chmod +x deployment/backup.sh
mkdir -p /backups

# Add to crontab — daily at 02:00
crontab -e
# Add: 0 2 * * * /home/ubuntu/crmpp/deployment/backup.sh >> /var/log/crmpp-backup.log 2>&1
```

### Restore from backup

```bash
# List available backups
ls /backups/

# Restore
gunzip -c /backups/crmpp_20250101_020000.sql.gz | \
  docker exec -i crmpp-postgres psql -U crmpp -d crmpp_operational
```

---

## Railway Deployment

Railway is the simplest cloud deployment option. It handles TLS, domains, and process management automatically.

### Architecture on Railway

Each service becomes a Railway service within one project:

| Railway Service | Source |
|---|---|
| PostgreSQL | Railway managed database |
| crmpp-api | Dockerfile at `src/CRMPP.Api/Dockerfile` |
| crmpp-syncworker | Dockerfile at `src/CRMPP.SyncWorker/Dockerfile` |
| crmpp-mocksystems | Dockerfile at `src/CRMPP.MockSystems/Dockerfile` |
| crmpp-dashboard | Dockerfile at `dashboard/crmpp-dashboard/Dockerfile` |

### Steps

**1. Create project**

```bash
npm install -g @railway/cli
railway login
railway new crmpp
```

**2. Add PostgreSQL service**

In the Railway dashboard: New Service → Database → PostgreSQL.
Copy the `DATABASE_URL` connection string.

**3. Deploy API**

```bash
railway service create crmpp-api
railway link crmpp-api

# Set environment variables in Railway dashboard or CLI:
railway variables set \
  ASPNETCORE_ENVIRONMENT=Production \
  ConnectionStrings__DefaultConnection="Host=...;Database=...;Username=...;Password=..." \
  WebshopApi__BaseUrl="https://crmpp-mocksystems.up.railway.app" \
  CrmApi__BaseUrl="https://crmpp-mocksystems.up.railway.app" \
  Cors__AllowedOrigins__0="https://crmpp-dashboard.up.railway.app" \
  EnableSwagger=false

# Set build config in railway.toml or dashboard:
# Dockerfile: src/CRMPP.Api/Dockerfile
# Build context: . (repo root)
```

**4. Deploy Sync Worker**

```bash
railway service create crmpp-syncworker
# Same environment variables as API (minus CORS, plus webshop/CRM URLs)
# Dockerfile: src/CRMPP.SyncWorker/Dockerfile (same context: repo root)
```

**5. Deploy Mock Systems**

```bash
railway service create crmpp-mocksystems
# Dockerfile: src/CRMPP.MockSystems/Dockerfile
# Context: src/CRMPP.MockSystems/
# No special environment variables needed
```

**6. Deploy Dashboard**

```bash
railway service create crmpp-dashboard
# Dockerfile: dashboard/crmpp-dashboard/Dockerfile
# Context: dashboard/crmpp-dashboard/
# Environment:
#   NEXT_PUBLIC_API_URL=https://crmpp-api.up.railway.app
#   API_URL=https://crmpp-api.up.railway.app  (server-side fetch inside Railway)
```

**7. Apply database schema**

Railway provides a PostgreSQL connection. Run init.sql via the Railway database query UI,
or use psql from your local machine:

```bash
psql "postgresql://user:password@railway-host:port/database" < db/init.sql
```

### Railway notes

- Internal service-to-service communication uses `*.railway.internal` URLs in Railway's private network. Set `WebshopApi__BaseUrl` to the internal URL (e.g., `http://crmpp-mocksystems.railway.internal:8080`) for zero-egress routing.
- Railway auto-scales to zero on the free plan — worker will restart on first ping.
- Railway provides auto-TLS for all services. No Caddy needed.
- Managed PostgreSQL on Railway includes daily backups.

---

## Render Deployment

Render is a good Railway alternative with a generous free tier for web services.

### Architecture on Render

| Render Service | Type | Source |
|---|---|---|
| PostgreSQL | Managed Database | Render managed |
| crmpp-api | Web Service | Dockerfile |
| crmpp-syncworker | Background Worker | Dockerfile |
| crmpp-mocksystems | Web Service | Dockerfile |
| crmpp-dashboard | Web Service | Dockerfile |

### Steps

**1. Create PostgreSQL database**

Render dashboard → New → PostgreSQL.
Note the Internal Database URL (used for services within Render) and External URL (for local access).

**2. Apply database schema**

```bash
psql "postgresql://user:password@render-external-host/database" < db/init.sql
```

**3. Deploy API**

Render dashboard → New → Web Service → Connect GitHub repo.

- **Build Command**: `dotnet publish src/CRMPP.Api/CRMPP.Api.csproj -c Release -o /app/publish`
- **Start Command**: `dotnet /app/publish/CRMPP.Api.dll`
- **Or use Docker**: select Dockerfile and set build context to repo root with `src/CRMPP.Api/Dockerfile`

Environment variables:
```
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=<render-internal-db-url>
WebshopApi__BaseUrl=https://crmpp-mocksystems.onrender.com
CrmApi__BaseUrl=https://crmpp-mocksystems.onrender.com
Cors__AllowedOrigins__0=https://crmpp-dashboard.onrender.com
```

**4. Deploy Sync Worker**

Render dashboard → New → Background Worker.
Same environment variables as API (minus CORS).
Dockerfile: `src/CRMPP.SyncWorker/Dockerfile`

**5. Deploy Mock Systems**

Render dashboard → New → Web Service.
Build context: `src/CRMPP.MockSystems/`.

**6. Deploy Dashboard**

Render dashboard → New → Web Service.
Build context: `dashboard/crmpp-dashboard/`.

Environment:
```
NEXT_PUBLIC_API_URL=https://crmpp-api.onrender.com
API_URL=https://crmpp-api.onrender.com
```

### Render notes

- Render free tier services spin down after 15 minutes of inactivity. The sync worker's scheduled runs will wake it up.
- Managed PostgreSQL on Render includes automatic daily backups.
- Use Render's Internal Service URLs for zero-egress inter-service communication.
- Render auto-provisions TLS for all services.

---

## Environment Variables Reference

| Variable | Where Used | Description |
|---|---|---|
| `POSTGRES_DB` | All | PostgreSQL database name |
| `POSTGRES_USER` | All | PostgreSQL username |
| `POSTGRES_PASSWORD` | All | PostgreSQL password (use a strong password in production) |
| `ASPNETCORE_ENVIRONMENT` | API, Worker | `Development` or `Production` |
| `ConnectionStrings__DefaultConnection` | API, Worker | Full Npgsql connection string |
| `WebshopApi__BaseUrl` | API, Worker | Base URL of the mock webshop API |
| `CrmApi__BaseUrl` | API, Worker | Base URL of the mock CRM API |
| `Cors__AllowedOrigins__0` | API | Allowed dashboard origin for CORS |
| `EnableSwagger` | API | `true`/`false` — enable Swagger UI in non-Development |
| `ApplyMigrationsOnStartup` | API | `true` to run `MigrateAsync()` on startup (EF migrations only) |
| `NEXT_PUBLIC_API_URL` | Dashboard | Public API URL used by the browser |
| `API_URL` | Dashboard | Internal API URL used by Next.js server-side fetches |
| `DASHBOARD_URL` | Compose | Dashboard origin used in CORS (Compose variable substitution) |
| `API_PUBLIC_URL` | Compose | Public API URL (Compose variable substitution) |

### Connection string format (Npgsql)

```
Host=hostname;Database=dbname;Username=user;Password=pass;Port=5432
```

For SSL (managed databases on Railway/Render):

```
Host=hostname;Database=dbname;Username=user;Password=pass;SSL Mode=Require;Trust Server Certificate=true
```

---

## Security Checklist

- [ ] `.env` is in `.gitignore` and never committed
- [ ] `POSTGRES_PASSWORD` is a strong, unique password
- [ ] PostgreSQL port is not exposed publicly in production
- [ ] `Cors__AllowedOrigins__0` is set to the exact dashboard domain (not `*`)
- [ ] `EnableSwagger=false` in production (or restrict via IP)
- [ ] HTTPS is enforced by Caddy / Railway / Render (automatic TLS)
- [ ] Backups are running and have been tested
- [ ] Error responses do not leak stack traces (`ASPNETCORE_ENVIRONMENT=Production` suppresses them)
- [ ] Mock Systems API is not publicly accessible in a real client deployment
