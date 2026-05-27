# CRMPP — Operational Data & CRM Synchronization

A practical backend integration platform that connects a webshop, normalizes customer data, and keeps a CRM in sync — built as a realistic SMB operational system.

---

## Architecture

```
Mock Webshop API  ──►  Sync Worker  ──►  PostgreSQL  ──►  CRM (Mock)
                                              │
                                         CRMPP API
                                              │
                                       Dashboard (Next.js)
```

---

## Projects

| Project | Type | Purpose |
|---|---|---|
| `CRMPP.Domain` | Class Library | Entities, enums, domain constants |
| `CRMPP.Application` | Class Library | Service interfaces, DTOs |
| `CRMPP.Infrastructure` | Class Library | EF Core context, HTTP clients, repositories |
| `CRMPP.Services` | Class Library | Sync and reporting service implementations |
| `CRMPP.Api` | Web API | REST API for the operational database + reporting |
| `CRMPP.SyncWorker` | Worker Service | Background sync orchestration (orders, refunds, CRM) |
| `CRMPP.MockSystems` | Web API | Simulated webshop + CRM APIs with realistic fake data |
| `dashboard/crmpp-dashboard` | Next.js 15 | Operational dashboard — sync health, customers, reports |

---

## Quick Start

### With Docker Compose

```bash
cp .env.example .env
docker compose up --build
```

| Service | URL |
|---|---|
| API + Swagger | http://localhost:5000/swagger |
| API health | http://localhost:5000/health |
| Mock Systems Swagger | http://localhost:5100/swagger |
| Dashboard | http://localhost:3000 |
| PostgreSQL | localhost:5432 |

### Local Development (requires .NET 9 SDK + Node.js 20+)

```bash
# Start only PostgreSQL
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

---

## API Endpoints

| Group | Endpoint | Description |
|---|---|---|
| Health | `GET /health` | Database connectivity check |
| Customers | `GET /api/customers` | Paginated list with search + lifecycle filter |
| Customers | `GET /api/customers/{id}` | Customer detail with recent orders |
| Customers | `GET /api/customers/duplicates` | Merge candidates (pending) |
| Customers | `POST /api/customers/duplicates/{id}/dismiss` | Reject a merge candidate |
| Orders | `GET /api/orders` | Paginated order list |
| Orders | `GET /api/orders/{id}` | Order detail with items and refunds |
| Sync | `GET /api/sync/runs` | Sync run history |
| Sync | `GET /api/sync/failures` | Failed sync jobs |
| Sync | `POST /api/sync/failures/{id}/resolve` | Mark failure as resolved |
| Sync | `POST /api/sync/orders` | Trigger order sync manually |
| Sync | `POST /api/sync/crm` | Trigger CRM sync manually |
| Reports | `GET /api/reports/daily` | Daily sales aggregates |
| Reports | `GET /api/reports/monthly` | Monthly revenue summary |
| Reports | `GET /api/reports/sync-health` | Sync run outcome metrics |
| Reports | `GET /api/reports/lifecycle-distribution` | Customer lifecycle stage breakdown |
| Reports | `GET /api/reports/top-customers` | Top customers by revenue |
| Reports | `GET /api/reports/export/daily-sales.csv` | CSV export |
| Reports | `GET /api/reports/export/customer-metrics.csv` | CSV export |

---

## Database Schema

The schema is managed via `db/init.sql`. It runs automatically when the PostgreSQL container boots for the first time (Docker Compose only).

For non-Docker deployments:
```bash
psql -h your-host -U crmpp -d crmpp_operational < db/init.sql
```

EF Core migrations are supported as an alternative — see `deployment/README.md`.

---

## Deployment

See [`deployment/README.md`](deployment/README.md) for full instructions covering:

- Local development
- VPS deployment (Docker Compose + Caddy + automatic TLS)
- Railway deployment
- Render deployment

Additional deployment resources:

| File | Purpose |
|---|---|
| `deployment/Caddyfile` | Caddy reverse proxy config (subdomain + single-domain options) |
| `deployment/backup.sh` | Daily PostgreSQL backup with retention |
| `deployment/runbook.md` | Operational procedures (health checks, restores, secret rotation) |
| `deployment/troubleshooting.md` | Common issues and fixes |
| `deployment/checklist.md` | Pre-launch production readiness checklist |
| `docker-compose.prod.yml` | Production Compose file with Caddy |
| `.env.example` | All environment variable definitions with documentation |

---

## Dashboard Pages

| Page | URL | Description |
|---|---|---|
| Overview | `/` | KPI cards, revenue chart, sync health, lifecycle distribution |
| Sync Runs | `/sync` | Full sync run history with status |
| Failed Jobs | `/sync/failures` | Unresolved sync failures with resolve action |
| Customers | `/customers` | Searchable, paginated customer list |
| Customer Detail | `/customers/{id}` | Identity, revenue metrics, recent orders |
| Duplicates | `/duplicates` | Merge candidates with dismiss action |
| Orders | `/orders` | Paginated order list |
| Order Detail | `/orders/{id}` | Line items, amounts, refunds |
| Reports | `/reports` | Revenue charts, lifecycle breakdown, CSV exports |

---

## Technology Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 9 Web API + Worker Service |
| Database | PostgreSQL + Entity Framework Core 9 |
| Logging | Serilog (structured, console sink) |
| Resilience | Polly retry policies |
| Frontend | Next.js 15.1, TypeScript, Tailwind CSS, Recharts |
| Proxy | Caddy (automatic TLS) |
| Containers | Docker + Docker Compose |
| Deployment | Railway / Render / VPS |

---

## Project Phases

- **Phase 1** — Solution structure and domain modeling ✅
- **Phase 2** — Mock Systems API (webshop + CRM simulation) ✅
- **Phase 3** — Synchronization Worker (orders, refunds, customer normalization) ✅
- **Phase 4** — Duplicate detection and customer identity normalization ✅
- **Phase 5** — CRM synchronization and lifecycle stage management ✅
- **Phase 6** — Reporting layer (9 API endpoints, daily/monthly aggregates, CSV export) ✅
- **Phase 7** — Operational dashboard (Next.js 15, 9 pages, live data) ✅
- **Phase 8** — Production deployment (Dockerfiles, Caddy, backups, deployment docs) ✅
