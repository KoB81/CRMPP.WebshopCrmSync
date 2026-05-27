# CRMPP — Production Readiness Checklist

Work through this checklist before going live. Each item has a quick verification command or check.

---

## Infrastructure

- [ ] **VPS provisioned** — Ubuntu 22.04 or Debian 12, minimum 1 vCPU / 2 GB RAM
- [ ] **Docker Engine + Compose v2 installed**
  ```bash
  docker compose version  # → v2.x
  ```
- [ ] **Domain name configured** — A record pointing to the server IP
  ```bash
  dig +short api.yourdomain.com  # → server IP
  ```
- [ ] **Firewall rules** — only ports 80 and 443 open to the internet; 5432 (PostgreSQL) is NOT exposed
- [ ] **Repository cloned on the server**

---

## Secrets and Environment

- [ ] **`.env` created from `.env.example`** — `.env` is in `.gitignore` and not committed
- [ ] **`POSTGRES_PASSWORD` is a strong unique password** (not the example placeholder)
- [ ] **`API_PUBLIC_URL` set** — e.g., `https://api.yourdomain.com`
- [ ] **`DASHBOARD_URL` set** — e.g., `https://dashboard.yourdomain.com`
- [ ] **`ASPNETCORE_ENVIRONMENT=Production`** set for API and worker

---

## Database

- [ ] **Schema initialized** — `db/init.sql` ran on first container boot, or applied manually
  ```bash
  docker exec crmpp-postgres psql -U crmpp -d crmpp_operational -c "\dt"
  # Should list all tables: customers, orders, refunds, sync_runs, etc.
  ```
- [ ] **`POSTGRES_PASSWORD` updated inside the running database** if `.env` was changed after first boot
- [ ] **PostgreSQL not port-exposed** in `docker-compose.prod.yml` (no `ports:` section for postgres service)

---

## TLS / HTTPS

- [ ] **Caddy `Caddyfile` updated** — `yourdomain.com` replaced with actual domain
- [ ] **Caddy provisioned TLS** — first `up` may take 30–60 seconds to issue cert
  ```bash
  curl https://api.yourdomain.com/health
  # → no TLS error, returns {"status":"healthy"}
  ```
- [ ] **HTTP to HTTPS redirect** — Caddy does this automatically; verify:
  ```bash
  curl -I http://api.yourdomain.com
  # → 301 to https://
  ```

---

## API

- [ ] **Health endpoint responding**
  ```bash
  curl https://api.yourdomain.com/health
  # → {"status":"healthy","database":"connected","timestamp":"..."}
  ```
- [ ] **Swagger UI disabled in production**
  ```bash
  curl https://api.yourdomain.com/swagger
  # → 404 (not exposed)
  ```
  Ensure `EnableSwagger=false` (or not set — defaults to false in Production).
- [ ] **CORS set to exact dashboard URL** — not `*`, no trailing slash
  ```bash
  docker exec crmpp-api env | grep Cors
  ```
- [ ] **`ASPNETCORE_ENVIRONMENT=Production`** — suppresses stack traces in error responses

---

## Sync Worker

- [ ] **Worker container is running**
  ```bash
  docker compose -f docker-compose.prod.yml ps crmpp-syncworker
  ```
- [ ] **At least one successful sync run recorded**
  ```bash
  curl https://api.yourdomain.com/api/sync/runs | jq '.data[0].syncStatus'
  # → "completed"
  ```
- [ ] **Sync intervals configured** — review `Sync__OrderSyncIntervalMinutes` etc.

---

## Dashboard

- [ ] **Dashboard loads at `https://dashboard.yourdomain.com`**
- [ ] **Overview page shows live data** — MetricCards are not 0 / empty
- [ ] **All 9 pages load without errors**:
  - [ ] Overview (`/`)
  - [ ] Sync Runs (`/sync`)
  - [ ] Failed Jobs (`/sync/failures`)
  - [ ] Customers (`/customers`)
  - [ ] Customer detail (`/customers/{id}`)
  - [ ] Duplicates (`/duplicates`)
  - [ ] Orders (`/orders`)
  - [ ] Order detail (`/orders/{id}`)
  - [ ] Reports (`/reports`)
- [ ] **CSV export links produce downloads** — Reports page export buttons trigger file download

---

## Backups

- [ ] **Backup script is executable**
  ```bash
  chmod +x deployment/backup.sh
  ```
- [ ] **`/backups` directory exists** on the server
  ```bash
  mkdir -p /backups
  ```
- [ ] **Manual backup test passes**
  ```bash
  BACKUP_DIR=/backups bash deployment/backup.sh
  ls -lh /backups/
  # → shows crmpp_YYYYMMDD_HHMMSS.sql.gz
  ```
- [ ] **Backup integrity verified**
  ```bash
  gunzip -t /backups/crmpp_*.sql.gz && echo "OK"
  ```
- [ ] **Cron job configured for daily backups**
  ```bash
  crontab -l | grep backup.sh
  # → 0 2 * * * /path/to/crmpp/deployment/backup.sh >> /var/log/crmpp-backup.log 2>&1
  ```
- [ ] **Restore procedure tested at least once** in staging before going live

---

## Logging

- [ ] **Logs are structured JSON** (Serilog console sink) — readable via `docker logs`
  ```bash
  docker compose -f docker-compose.prod.yml logs crmpp-api --tail=10
  ```
- [ ] **No sensitive data in logs** — passwords, API keys should not appear in log output

---

## Security

- [ ] **`.env` excluded from git** — `git status` shows no `.env` file tracked
- [ ] **No secrets hardcoded** in any source file or `docker-compose.prod.yml`
- [ ] **Mock Systems API not publicly accessible** in a real client deployment (remove from prod compose or firewall it)
- [ ] **Error responses do not expose stack traces** — `ASPNETCORE_ENVIRONMENT=Production` is set
- [ ] **Caddy enforces HTTPS** — all traffic is encrypted in transit

---

## Post-Launch

- [ ] **Monitor Failed Jobs page for the first 48 hours** — resolve any initial sync failures
- [ ] **Verify report data is accumulating** — check `/reports` after 24 hours of operation
- [ ] **Confirm CRM records are updating** — spot-check a customer record in both the dashboard and the CRM
- [ ] **Review duplicate candidates** — `/duplicates` page should surface any cross-system matches
