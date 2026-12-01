#!/usr/bin/env bash
# PostgreSQL backup (custom format) of the platform database. Usage: scripts/db-backup.sh [output-dir]
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f .env ] && { set -a; . ./.env; set +a; }
OUT="${1:-./App_Data/backups}"; mkdir -p "$OUT"
FILE="$OUT/${DB_NAME:-InventryMgmt}-$(date +%Y%m%d-%H%M%S).dump"
PGPASSWORD="${DB_PASSWORD:-}" pg_dump -h "${DB_HOST:-localhost}" -p "${DB_PORT:-5431}" -U "${DB_USER:-postgres}" -d "${DB_NAME:-InventryMgmt}" -F c -f "$FILE"
sha256sum "$FILE" > "$FILE.sha256"
pg_restore --list "$FILE" >/dev/null && echo "Backup written and verified: $FILE"
