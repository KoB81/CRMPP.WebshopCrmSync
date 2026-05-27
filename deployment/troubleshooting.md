# CRMPP — Troubleshooting Guide

Common issues and their fixes.

---

## 1. API container fails to start — database connection error

**Symptom:** `crmpp-api` exits immediately or `/health` returns 503. Logs show:

```
Failed to connect to host 'crmpp-postgres'. Connection refused.
```

**Causes and fixes:**

- **PostgreSQL not ready yet.** The API starts before PostgreSQL finishes initializing. This is handled by `depends_on: condition: service_healthy` in `docker-compose.prod.yml`, but may still occur on slow systems.
  ```bash
  # Check postgres health
  docker compose -f docker-compose.prod.yml ps crmpp-postgres
  # If "starting" — wait 10 seconds and retry
  docker compose -f docker-compose.prod.yml restart crmpp-api
  ```

- **Wrong connection string.** Verify `ConnectionStrings__DefaultConnection` matches the running postgres service name and credentials.
  ```bash
  docker exec crmpp-api env | grep ConnectionStrings
  # Should contain: Host=crmpp-postgres;Database=crmpp_operational;Username=crmpp;Password=...
  ```

- **Database schema not initialized.** On first boot, `db/init.sql` must have run. Check:
  ```bash
  docker exec crmpp-postgres psql -U crmpp -d crmpp_operational -c "\dt"
  # Should list: customers, orders, sync_runs, etc.
  ```

---

## 2. Webshop API returns errors — orders not syncing

**Symptom:** Sync worker logs show HTTP errors when fetching from the webshop API. Sync runs show `failed` status.

**Causes and fixes:**

- **Mock Systems container not running.**
  ```bash
  docker compose -f docker-compose.prod.yml ps crmpp-mocksystems
  # If not running:
  docker compose -f docker-compose.prod.yml start crmpp-mocksystems
  ```

- **Wrong `WebshopApi__BaseUrl`.** The URL must be reachable from inside the sync worker container.
  - In Docker Compose: use `http://crmpp-mocksystems:8080` (internal service name)
  - In Railway: use the internal `.railway.internal` URL
  - Verify: `docker exec crmpp-syncworker env | grep WebshopApi`

- **Webshop API health:**
  ```bash
  curl http://localhost:5100/health
  # → {"status":"healthy","service":"mock-systems"}
  ```

---

## 3. Dashboard cannot reach the API — blank page or "Failed to fetch"

**Symptom:** Dashboard loads but shows empty data or network errors in the browser console.

**Causes and fixes:**

- **`NEXT_PUBLIC_API_URL` not set or wrong.** This is the URL the browser uses to reach the API. In production it must be the public API URL (e.g., `https://api.yourdomain.com`).
  ```bash
  docker exec crmpp-dashboard env | grep NEXT_PUBLIC_API_URL
  ```

- **`API_URL` misconfigured for server-side fetches.** Next.js server-side rendering fetches use `API_URL` (internal Docker URL). If this resolves to `localhost:5000` inside the container it will fail.
  ```bash
  docker exec crmpp-dashboard env | grep API_URL
  # Should be: http://crmpp-api:8080  (inside Docker Compose)
  ```

- **Caddy not proxying correctly.** Check Caddy logs:
  ```bash
  docker compose -f docker-compose.prod.yml logs caddy --tail=50
  ```
  Verify `Caddyfile` has the correct domain and the API service name matches.

---

## 4. CORS errors in the browser

**Symptom:** Browser console shows `Access-Control-Allow-Origin` errors when the dashboard calls the API.

**Causes and fixes:**

- **Dashboard URL not in the allowed origins list.** The `Cors__AllowedOrigins__0` environment variable on the API must exactly match the dashboard origin (scheme + host + port).
  ```bash
  # Check current CORS config
  docker exec crmpp-api env | grep Cors
  # Should show: Cors__AllowedOrigins__0=https://dashboard.yourdomain.com
  ```

- **Trailing slash mismatch.** `https://dashboard.yourdomain.com` and `https://dashboard.yourdomain.com/` are treated differently. Remove the trailing slash.

- **Multiple allowed origins.** To allow both local dev and production, add a second origin:
  ```yaml
  environment:
    Cors__AllowedOrigins__0: "https://dashboard.yourdomain.com"
    Cors__AllowedOrigins__1: "http://localhost:3000"
  ```

---

## 5. EF Core migrations error on startup

**Symptom:** API logs show:

```
System.InvalidOperationException: No pending migrations. The model is up to date.
```
or
```
Microsoft.EntityFrameworkCore.Migrations: No migrations were found.
```

**Cause:** `ApplyMigrationsOnStartup=true` is set but EF Core migrations have not been generated. The project uses `db/init.sql` for schema management by default — migrations are optional.

**Fix:**

- If using `db/init.sql` (default): set `ApplyMigrationsOnStartup=false`. Schema is applied by the postgres init script on first container boot.
- If you want EF Core migrations: generate them first:
  ```bash
  cd src/CRMPP.Infrastructure
  dotnet ef migrations add InitialCreate --startup-project ../CRMPP.Api
  ```
  Then rebuild and redeploy before setting `ApplyMigrationsOnStartup=true`.

---

## 6. Sync worker keeps retrying the same jobs — failures accumulate

**Symptom:** `/api/sync/failures?resolved=false` grows over time. The same `externalReference` appears repeatedly.

**Causes and fixes:**

- **External API consistently returning errors.** Check the webshop/CRM mock API health. If it's down, failures will accumulate until it recovers.

- **Data integrity issue.** A particular order or customer may have malformed data that causes processing to fail every time. Query the database to inspect:
  ```bash
  docker exec -it crmpp-postgres psql -U crmpp -d crmpp_operational
  ```
  ```sql
  SELECT external_reference, error_message, retry_count
  FROM sync_failures
  WHERE resolved = false
  ORDER BY retry_count DESC
  LIMIT 20;
  ```

- **Mark as resolved and skip.** After investigation, resolve the failure to stop retrying:
  ```bash
  curl -X POST https://api.yourdomain.com/api/sync/failures/{id}/resolve
  ```

---

## 7. Reports show no data or zero values

**Symptom:** Revenue reports return empty arrays or zero values despite orders existing in the database.

**Causes and fixes:**

- **Date range parameters wrong.** Check the `from` and `to` query params.
  ```bash
  curl "https://api.yourdomain.com/api/reports/daily?from=2025-01-01&to=2025-01-31"
  ```

- **No orders in the database yet.** Verify:
  ```bash
  docker exec -it crmpp-postgres psql -U crmpp -d crmpp_operational \
    -c "SELECT COUNT(*) FROM orders;"
  ```
  If 0 — sync worker may not have run yet. Trigger manually:
  ```bash
  curl -X POST https://api.yourdomain.com/api/sync/orders
  ```

- **Orders exist but `net_total` is 0.** May indicate a calculation issue during sync. Check the order data:
  ```sql
  SELECT id, gross_total, refunded_total, net_total FROM orders LIMIT 10;
  ```

---

## 8. Dashboard shows wrong dates or timezone offset

**Symptom:** Report dates are off by several hours. Orders appear in the wrong day.

**Cause:** `Reporting__BusinessTimeZone` is set to UTC or not configured. Dates are being grouped by UTC boundaries instead of local business time.

**Fix:**

Set the correct IANA timezone for the business:
```bash
# In .env or Railway/Render dashboard:
Reporting__BusinessTimeZone=Europe/Budapest
```

Verify the available timezone name: [IANA Time Zone Database](https://www.iana.org/time-zones)

After updating, restart the API and sync worker:
```bash
docker compose -f docker-compose.prod.yml restart crmpp-api crmpp-syncworker
```

---

## 9. CRM sync stuck — customers not updating in the CRM

**Symptom:** Customer lifecycle stages are updating in the operational database but the CRM is not reflecting changes. Sync runs succeed but CRM records are stale.

**Causes and fixes:**

- **`CrmApi__BaseUrl` pointing to wrong endpoint.**
  ```bash
  docker exec crmpp-syncworker env | grep CrmApi
  ```

- **CRM API (Mock Systems) is down.**
  ```bash
  curl http://localhost:5100/swagger
  # Should show the Swagger UI
  ```

- **CRM sync interval set too high.** Check and override:
  ```bash
  docker exec crmpp-syncworker env | grep Sync__
  # Set: Sync__CrmSyncIntervalMinutes=5
  ```

- **CRM sync failures.** Check for CRM-specific failures:
  ```bash
  curl "https://api.yourdomain.com/api/sync/failures?resolved=false" | \
    jq '[.data[] | select(.entityType == "CrmContact")]'
  ```

---

## 10. PostgreSQL: permission denied or authentication failed

**Symptom:** Logs show:
```
FATAL: password authentication failed for user "crmpp"
```
or
```
FATAL: permission denied for database "crmpp_operational"
```

**Causes and fixes:**

- **Password mismatch between `.env` and the database.** The password in `POSTGRES_PASSWORD` is only applied when the PostgreSQL container is initialized for the first time. Changing it in `.env` after initialization does not change the database password.

  Fix — update the password inside the running database:
  ```bash
  docker exec -it crmpp-postgres psql -U crmpp -d postgres \
    -c "ALTER USER crmpp WITH PASSWORD 'new-password';"
  ```
  Then update `POSTGRES_PASSWORD` and `ConnectionStrings__DefaultConnection` in `.env` and restart.

- **Volume from old deployment with different credentials.** If you changed the user or database name, the existing volume has the old setup. To reset:
  ```bash
  # WARNING: This deletes all data!
  docker compose -f docker-compose.prod.yml down -v
  docker compose -f docker-compose.prod.yml up -d
  # Then apply init.sql manually
  ```
