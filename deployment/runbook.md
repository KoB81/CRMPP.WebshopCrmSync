# CRMPP — Operational Runbook

Day-to-day operating procedures for the CRMPP operational platform.

---

## Table of Contents

- [Check System Health](#check-system-health)
- [Restart Services](#restart-services)
- [Retry Failed Sync Jobs](#retry-failed-sync-jobs)
- [Investigate Reporting Mismatch](#investigate-reporting-mismatch)
- [Restore Database from Backup](#restore-database-from-backup)
- [Rotate Secrets](#rotate-secrets)
- [View Logs](#view-logs)
- [Monitor Sync Health](#monitor-sync-health)

---

## Check System Health

### Quick status (all services)

```bash
# VPS — check all containers
docker compose -f docker-compose.prod.yml ps

# Expected: all services show "Up" and "healthy"
# crmpp-api      Up (healthy)
# crmpp-syncworker  Up
# crmpp-postgres    Up (healthy)
# caddy            Up
```

### API health endpoint

```bash
curl https://api.yourdomain.com/health
# → {"status":"healthy","database":"connected","timestamp":"..."}

# If you get 503:
# → database connection failed — check PostgreSQL container
# → check CRMPP.Api logs: docker compose -f docker-compose.prod.yml logs crmpp-api --tail=100
```

### Dashboard reachability

```bash
curl -o /dev/null -w "%{http_code}" https://dashboard.yourdomain.com
# → 200 means Next.js is serving correctly
```

### PostgreSQL connectivity

```bash
docker exec crmpp-postgres pg_isready -U crmpp -d crmpp_operational
# → /var/run/postgresql:5432 - accepting connections
```

---

## Restart Services

### Restart a single service

```bash
docker compose -f docker-compose.prod.yml restart crmpp-api
docker compose -f docker-compose.prod.yml restart crmpp-syncworker
docker compose -f docker-compose.prod.yml restart crmpp-dashboard
```

### Full stack restart (no data loss)

```bash
docker compose -f docker-compose.prod.yml down
docker compose -f docker-compose.prod.yml up -d
```

### Restart with fresh build (after code update)

```bash
git pull
docker compose -f docker-compose.prod.yml up -d --build
```

### Caddy restart (TLS cert refresh)

```bash
docker compose -f docker-compose.prod.yml restart caddy
```

---

## Retry Failed Sync Jobs

The sync worker retries automatically according to its configured policy. For manual intervention:

### View failed jobs via dashboard

Navigate to **Failed Jobs** (`/sync/failures`) in the dashboard. Click **Resolve** to mark a failure as manually resolved after investigation.

### View failed jobs via API

```bash
curl https://api.yourdomain.com/api/sync/failures?resolved=false
```

### Manually resolve a failure via API

```bash
curl -X POST https://api.yourdomain.com/api/sync/failures/{id}/resolve
```

### Trigger a manual sync run

```bash
# Trigger order synchronization
curl -X POST https://api.yourdomain.com/api/sync/orders

# Trigger CRM synchronization
curl -X POST https://api.yourdomain.com/api/sync/crm
```

### View recent sync run history

```bash
curl https://api.yourdomain.com/api/sync/runs?pageSize=20
```

---

## Investigate Reporting Mismatch

If reported revenue numbers look inconsistent:

### 1. Check sync health

```bash
curl https://api.yourdomain.com/api/reports/sync-health
# Look for: failedRuns, totalRecordsFailed, recentFailures
```

### 2. Check for unresolved sync failures

```bash
curl https://api.yourdomain.com/api/sync/failures?resolved=false
# Failures here mean orders/refunds may not have been imported
```

### 3. Query the database directly

```bash
docker exec -it crmpp-postgres psql -U crmpp -d crmpp_operational
```

Useful queries:

```sql
-- Check total orders and revenue
SELECT
    COUNT(*) AS order_count,
    SUM(gross_total) AS gross_revenue,
    SUM(net_total) AS net_revenue
FROM orders
WHERE ordered_at >= NOW() - INTERVAL '30 days';

-- Check refund totals
SELECT COUNT(*), SUM(refund_amount) FROM refunds
WHERE refunded_at >= NOW() - INTERVAL '30 days';

-- Check orders imported from webshop today
SELECT COUNT(*), MIN(created_at), MAX(created_at)
FROM orders
WHERE created_at >= CURRENT_DATE;

-- Check for duplicate orders (should return 0)
SELECT webshop_order_id, COUNT(*) AS cnt
FROM orders
GROUP BY webshop_order_id
HAVING COUNT(*) > 1;
```

### 4. Check sync run logs

```bash
docker compose -f docker-compose.prod.yml logs crmpp-syncworker --tail=200
# Look for: "Importing orders", "Error", "RecordsProcessed", "RecordsFailed"
```

### 5. Check reporting timezone

Ensure `Reporting__BusinessTimeZone` is set to the correct IANA timezone (e.g., `Europe/Budapest`). A timezone mismatch shifts which orders fall into which day boundary.

---

## Restore Database from Backup

> ⚠️ This operation replaces all data in the database. Only proceed after confirming the backup file is valid and the decision to restore is correct.

### List available backups

```bash
ls -lh /backups/crmpp_*.sql.gz
```

### Restore procedure

```bash
# 1. Stop the API and worker (prevent writes during restore)
docker compose -f docker-compose.prod.yml stop crmpp-api crmpp-syncworker crmpp-dashboard

# 2. Drop and recreate the database
docker exec -it crmpp-postgres psql -U crmpp -d postgres -c \
  "DROP DATABASE crmpp_operational; CREATE DATABASE crmpp_operational OWNER crmpp;"

# 3. Restore from backup
gunzip -c /backups/crmpp_20250101_020000.sql.gz | \
  docker exec -i crmpp-postgres psql -U crmpp -d crmpp_operational

# 4. Restart all services
docker compose -f docker-compose.prod.yml start crmpp-api crmpp-syncworker crmpp-dashboard

# 5. Verify
curl https://api.yourdomain.com/health
```

### Verify backup integrity (without restoring)

```bash
gunzip -t /backups/crmpp_20250101_020000.sql.gz && echo "OK"
```

---

## Rotate Secrets

### Rotate PostgreSQL password

> ⚠️ Must update all services simultaneously to avoid downtime.

```bash
# 1. Generate a new password
NEW_PASS=$(openssl rand -base64 32)

# 2. Update the password inside PostgreSQL
docker exec -it crmpp-postgres psql -U crmpp -d postgres \
  -c "ALTER USER crmpp WITH PASSWORD '$NEW_PASS';"

# 3. Update .env
nano .env
# Update: POSTGRES_PASSWORD=<new_password>
# Update: ConnectionStrings__DefaultConnection (if hardcoded)

# 4. Restart services to pick up new connection string
docker compose -f docker-compose.prod.yml up -d
```

### Rotate other secrets

For secrets passed via environment variables (Railway/Render), update them through the provider's dashboard or CLI, then trigger a redeploy. Services will restart with the new values.

---

## View Logs

### Follow logs for a service

```bash
docker compose -f docker-compose.prod.yml logs -f crmpp-api
docker compose -f docker-compose.prod.yml logs -f crmpp-syncworker
docker compose -f docker-compose.prod.yml logs -f crmpp-dashboard
```

### Last N lines (no follow)

```bash
docker compose -f docker-compose.prod.yml logs crmpp-api --tail=100
docker compose -f docker-compose.prod.yml logs crmpp-syncworker --tail=200
```

### All services at once

```bash
docker compose -f docker-compose.prod.yml logs --tail=50
```

### Caddy access logs

```bash
docker compose -f docker-compose.prod.yml logs caddy --tail=100
```

---

## Monitor Sync Health

### Sync health summary

```bash
curl https://api.yourdomain.com/api/reports/sync-health | jq .
```

Key fields to watch:
- `successRate` — should be above 95%
- `totalRecordsFailed` — should be close to 0
- `lastSuccessfulSyncAt` — should be within the last sync interval (typically 5–15 minutes)

### Check sync intervals (current config)

```bash
docker exec crmpp-api env | grep Sync__
# Should show: Sync__OrderSyncIntervalMinutes, Sync__RefundSyncIntervalMinutes, Sync__CrmSyncIntervalMinutes
```

### Alert if sync hasn't run recently

Run this as a cron job or monitoring check:

```bash
#!/usr/bin/env bash
LAST_SYNC=$(curl -s https://api.yourdomain.com/api/reports/sync-health | jq -r '.lastSyncAt')
echo "Last sync: ${LAST_SYNC}"
# Compare against current time to detect stalled sync worker
```
