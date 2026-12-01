#!/usr/bin/env bash
# Restore a backup into a NEW database (never overwrites an existing database).
# Usage: scripts/db-restore.sh <backup.dump> <target-database-name>
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f .env ] && { set -a; . ./.env; set +a; }
FILE="${1:?backup file required}"; TARGET="${2:?target database name required}"
export PGPASSWORD="${DB_PASSWORD:-}"
H="${DB_HOST:-localhost}"; P="${DB_PORT:-5431}"; U="${DB_USER:-postgres}"
if [ -f "$FILE.sha256" ]; then sha256sum -c "$FILE.sha256"; fi
if psql -h "$H" -p "$P" -U "$U" -d postgres -tAc "SELECT 1 FROM pg_database WHERE datname='$TARGET'" | grep -q 1; then
  echo "Database $TARGET already exists – choose a new name (safety: restores never overwrite)."; exit 1
fi
createdb -h "$H" -p "$P" -U "$U" "$TARGET"
pg_restore -h "$H" -p "$P" -U "$U" -d "$TARGET" --no-owner "$FILE"
echo "Restored into $TARGET. Point DB_NAME in .env to $TARGET and restart to switch."
