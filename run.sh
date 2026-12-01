#!/usr/bin/env bash
# Inventory Management – One Solution : one-command launcher (Linux / macOS)
# Usage: ./run.sh            development mode (API + Vite dev server)
#        ./run.sh --prod     build the frontend into the API and run a single production process
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"
cd "$ROOT"
MODE="${1:-dev}"
red() { printf "\033[31m%s\033[0m\n" "$*"; }; green() { printf "\033[32m%s\033[0m\n" "$*"; }; info() { printf "\033[36m▶ %s\033[0m\n" "$*"; }

# 1. Configuration (.env)
if [ -f .env ]; then set -a; . ./.env; set +a; else info ".env not found – using defaults (copy .env.example to .env to customise)"; fi
DB_HOST="${DB_HOST:-localhost}"; DB_PORT="${DB_PORT:-5431}"; DB_NAME="${DB_NAME:-InventryMgmt}"; DB_USER="${DB_USER:-postgres}"
API_PORT="${API_PORT:-5080}"; FRONTEND_PORT="${FRONTEND_PORT:-5173}"
export DB_HOST DB_PORT DB_NAME DB_USER DB_PASSWORD="${DB_PASSWORD:-}"
export App__DataPath="${APP_DATA_PATH:-$ROOT/App_Data}"
[ -n "${JWT_SECRET:-}" ] && export Jwt__Secret="$JWT_SECRET"
export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
[ -z "$DB_PASSWORD" ] && info "DB_PASSWORD is empty – set it in .env if your PostgreSQL user needs a password."

# 2. Prerequisites
for d in "${DOTNET_ROOT:-}" "$HOME/.dotnet" /usr/share/dotnet /opt/dotnet; do command -v dotnet >/dev/null 2>&1 && break; [ -n "$d" ] && [ -x "$d/dotnet" ] && export PATH="$d:$PATH"; done
command -v dotnet >/dev/null 2>&1 || { red "✗ .NET SDK not found. Install .NET 10 SDK: https://dotnet.microsoft.com/download"; exit 1; }
dotnet --list-sdks | grep -q '^10\.' || { red "✗ .NET 10 SDK is required (found: $(dotnet --list-sdks | tr '\n' ' '))"; exit 1; }
green "✓ .NET $(dotnet --version)"
command -v node >/dev/null 2>&1 || { red "✗ Node.js not found. Install Node.js 20+ : https://nodejs.org"; exit 1; }
NODE_MAJOR=$(node -p 'process.versions.node.split(".")[0]'); [ "$NODE_MAJOR" -ge 20 ] || { red "✗ Node.js 20+ required (found $(node -v))"; exit 1; }
command -v npm >/dev/null 2>&1 || { red "✗ npm not found"; exit 1; }
green "✓ Node $(node -v), npm $(npm -v)"

# 3. PostgreSQL connectivity
if command -v pg_isready >/dev/null 2>&1; then
  pg_isready -h "$DB_HOST" -p "$DB_PORT" -q || { red "✗ PostgreSQL is not reachable at $DB_HOST:$DB_PORT. Start PostgreSQL or fix DB_HOST/DB_PORT in .env"; exit 1; }
  green "✓ PostgreSQL reachable at $DB_HOST:$DB_PORT"
else
  (exec 3<>"/dev/tcp/$DB_HOST/$DB_PORT") 2>/dev/null || { red "✗ Cannot open a TCP connection to PostgreSQL at $DB_HOST:$DB_PORT"; exit 1; }
  green "✓ PostgreSQL port $DB_PORT open on $DB_HOST"
fi

# 4. Free ports (pick the next free port on conflict)
port_free() { ! (exec 3<>"/dev/tcp/127.0.0.1/$1") 2>/dev/null; }
while ! port_free "$API_PORT"; do info "Port $API_PORT busy – trying $((API_PORT+1))"; API_PORT=$((API_PORT+1)); done
while ! port_free "$FRONTEND_PORT"; do info "Port $FRONTEND_PORT busy – trying $((FRONTEND_PORT+1))"; FRONTEND_PORT=$((FRONTEND_PORT+1)); done

# 5. Build + database (create if missing, apply migrations, seed system data – never drops data)
info "Restoring tools and building backend…"
dotnet tool restore >/dev/null
dotnet build src/InventoryManagement.API -c Release -nologo -v q
info "Creating/migrating database $DB_NAME and seeding system data…"
dotnet run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API -- migrate || { red "✗ Database initialisation failed – check the messages above (credentials, permissions)."; exit 1; }
green "✓ Database ready"

# 6. Frontend dependencies
if [ ! -d frontend/node_modules ]; then info "Installing frontend packages…"; (cd frontend && npm ci --no-audit --no-fund || npm install --no-audit --no-fund); fi

PIDS=()
cleanup() { info "Stopping…"; for p in "${PIDS[@]:-}"; do kill "$p" 2>/dev/null || true; done; }
trap cleanup EXIT INT TERM

if [ "$MODE" = "--prod" ]; then
  info "Building frontend for production…"
  (cd frontend && npm run build)
  rm -rf src/InventoryManagement.API/wwwroot && cp -r frontend/dist src/InventoryManagement.API/wwwroot
  dotnet build src/InventoryManagement.API -c Release -nologo -v q
  ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS="http://0.0.0.0:$API_PORT" dotnet run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API &
  PIDS+=($!)
  APP_URL="http://localhost:$API_PORT"
else
  ASPNETCORE_URLS="http://localhost:$API_PORT" dotnet run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API &
  PIDS+=($!)
  (cd frontend && VITE_API_PROXY="http://localhost:$API_PORT" FRONTEND_PORT="$FRONTEND_PORT" npx vite --port "$FRONTEND_PORT" --strictPort --host) &
  PIDS+=($!)
  APP_URL="http://localhost:$FRONTEND_PORT"
fi

info "Waiting for the API…"
for i in $(seq 1 60); do curl -fs "http://localhost:$API_PORT/api/v1/public/health" >/dev/null 2>&1 && break; sleep 1; done
echo
green "════════════════════════════════════════════════════════════"
green "  Inventory Management – One Solution is running"
green "  Web application : $APP_URL"
green "  API             : http://localhost:$API_PORT/api/v1"
green "  Swagger         : http://localhost:$API_PORT/swagger"
if [ -f "$App__DataPath/setup-token.txt" ]; then
  green "  First-run setup token : $(cat "$App__DataPath/setup-token.txt")"
fi
green "  Press Ctrl+C to stop."
green "════════════════════════════════════════════════════════════"
wait
