#!/usr/bin/env bash
# Development: add a migration          scripts/migrate.sh add <Name>
# Any environment: apply migrations     scripts/migrate.sh apply
# Production: generate idempotent SQL   scripts/migrate.sh script   (review, then run with psql)
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f .env ] && { set -a; . ./.env; set +a; }
export DB_CONNECTION="Host=${DB_HOST:-localhost};Port=${DB_PORT:-5431};Database=${DB_NAME:-InventryMgmt};Username=${DB_USER:-postgres};Password=${DB_PASSWORD:-}"
dotnet tool restore >/dev/null
case "${1:-apply}" in
  add) dotnet ef migrations add "${2:?name required}" -p src/InventoryManagement.Persistence -s src/InventoryManagement.Persistence -o Migrations ;;
  apply) dotnet run --project src/InventoryManagement.API -- migrate ;;
  script) dotnet ef migrations script --idempotent -p src/InventoryManagement.Persistence -s src/InventoryManagement.Persistence -o database/migrations.sql && echo "Written database/migrations.sql" ;;
  *) echo "usage: migrate.sh add <Name> | apply | script"; exit 1 ;;
esac
