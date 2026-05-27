#!/usr/bin/env bash
# =============================================================================
# CRMPP — PostgreSQL Backup Script
# =============================================================================
# Dumps the operational database to a gzip-compressed SQL file.
# Intended to run daily via cron on the VPS.
#
# Setup:
#   chmod +x deployment/backup.sh
#   crontab -e
#   # Run daily at 02:00
#   0 2 * * * /path/to/project/deployment/backup.sh >> /var/log/crmpp-backup.log 2>&1
#
# Restore:
#   gunzip -c /backups/crmpp_20250101_020000.sql.gz | \
#     docker exec -i crmpp-postgres psql -U crmpp -d crmpp_operational
# =============================================================================

set -euo pipefail

# ── Configuration ─────────────────────────────────────────────────────────────
BACKUP_DIR="${BACKUP_DIR:-/backups}"
CONTAINER="${POSTGRES_CONTAINER:-crmpp-postgres}"
DB_NAME="${POSTGRES_DB:-crmpp_operational}"
DB_USER="${POSTGRES_USER:-crmpp}"
RETENTION_DAYS="${BACKUP_RETENTION_DAYS:-7}"
TIMESTAMP=$(date +%Y%m%d_%H%M%S)
BACKUP_FILE="${BACKUP_DIR}/crmpp_${TIMESTAMP}.sql.gz"

# ── Run ───────────────────────────────────────────────────────────────────────
log() { echo "[$(date '+%Y-%m-%d %H:%M:%S')] $*"; }

log "Starting backup → ${BACKUP_FILE}"

mkdir -p "${BACKUP_DIR}"

# Dump database and compress in one pipe
docker exec "${CONTAINER}" \
    pg_dump -U "${DB_USER}" -d "${DB_NAME}" --no-password \
    | gzip > "${BACKUP_FILE}"

BACKUP_SIZE=$(du -sh "${BACKUP_FILE}" | cut -f1)
log "Backup complete: ${BACKUP_FILE} (${BACKUP_SIZE})"

# ── Retention cleanup ─────────────────────────────────────────────────────────
DELETED=$(find "${BACKUP_DIR}" -name "crmpp_*.sql.gz" -mtime "+${RETENTION_DAYS}" -print -delete | wc -l)
if [ "${DELETED}" -gt 0 ]; then
    log "Cleaned ${DELETED} backup(s) older than ${RETENTION_DAYS} days"
fi

log "Done"
