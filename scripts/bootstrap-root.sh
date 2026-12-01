#!/usr/bin/env bash
# Secure CLI bootstrap of the first Root Admin (alternative to the web first-run setup).
# Usage: ROOT_ADMIN_PASSWORD='S3cure!Pass' scripts/bootstrap-root.sh <username> <email> [full name]
set -euo pipefail
cd "$(dirname "$0")/.."
[ -f .env ] && { set -a; . ./.env; set +a; }
export App__DataPath="${APP_DATA_PATH:-$(pwd)/App_Data}"
dotnet run --project src/InventoryManagement.API -- bootstrap-root --username "${1:?username}" --email "${2:?email}" --name "${3:-$1}"
