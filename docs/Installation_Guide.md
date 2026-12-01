# Prerequisites

| Software | Version | Notes |
|---|---|---|
| .NET SDK | 10.0.x | `dotnet --list-sdks` must show a 10.x SDK. Production servers may use the ASP.NET Core 10 runtime with a published build. |
| Node.js / npm | Node 20+ | Used only to build/serve the React frontend. |
| PostgreSQL | 14+ (tested 16) | Default connection: host `localhost`, port **5431**, database **InventryMgmt**, user `postgres`. |
| PostgreSQL client tools | optional | `pg_dump` / `pg_restore` / `pg_isready` for backups and connectivity checks. |
| Git | any | To clone the repository. |

# Configuration

All configuration comes from `appsettings.json`, an optional `appsettings.Local.json`, and environment variables. **Secrets are never committed** – put them in `.env` (git-ignored):

```bash
cp .env.example .env
```

| Variable | Default | Purpose |
|---|---|---|
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER` | localhost, 5431, InventryMgmt, postgres | PostgreSQL connection |
| `DB_PASSWORD` | – | PostgreSQL password (environment only) |
| `API_PORT`, `FRONTEND_PORT` | 5080, 5173 | Ports (next free port is used automatically on conflict) |
| `APP_DATA_PATH` | `./App_Data` | Keys, uploads, backups, report exports, logs |
| `JWT_SECRET` | random per installation | Optional fixed JWT signing secret (≥ 32 chars); otherwise generated in `App_Data/keys/jwt.key` |
| `ASPNETCORE_ENVIRONMENT` | Development | `Production` enables HSTS and generic error messages |

Additional settings in `src/InventoryManagement.API/appsettings.json`: `Jwt:AccessTokenMinutes` (30), `Jwt:RefreshTokenDays` (7), `Cors:Origins`, `RateLimit:AuthPerMinute` (20), `Jobs:IntervalMinutes` (15), `Backup:PgDumpPath`, `Database:AutoMigrate` (true).

# One-command start

| Platform | Command |
|---|---|
| Linux / macOS | `./run.sh` |
| Windows PowerShell | `.\run.ps1` |
| Windows Command Prompt | `run.bat` |
| Production build (single process serving API + UI) | `./run.sh --prod` / `.\run.ps1 -Prod` |

The launcher performs, in order:

1. Loads `.env`.
2. Checks the .NET 10 SDK, Node.js 20+ and npm (clear error and download link if missing).
3. Checks PostgreSQL connectivity (`pg_isready` or a TCP probe).
4. Picks free ports.
5. Restores tools and builds the backend.
6. Runs `InventoryManagement.API migrate`: **creates the database if it does not exist**, applies pending EF Core migrations and seeds system data (module catalogue, business types, inventory levels, module templates, permanent Free plan). No user accounts are seeded.
7. Installs frontend packages on first run.
8. Starts the API and the Vite frontend (or, with `--prod`, builds the frontend into the API's `wwwroot`).
9. Waits for `/api/v1/public/health` and prints the web URL, API URL, Swagger URL and – before installation – the first-run **setup token**.

Press **Ctrl+C** to stop both processes.

# First-run setup

Open the web URL. Until a Root Admin exists every page redirects to **Initial setup**. Enter the setup token (console / `App_Data/setup-token.txt`), the application name and URL, and the Root Admin username, email and password. After completion the setup endpoint returns *409 Already installed* forever.

For headless servers:

```bash
ROOT_ADMIN_PASSWORD='S3cure!Passw0rd' scripts/bootstrap-root.sh rootadmin root@example.com "Platform Admin"
```

# Database migrations

| Task | Command |
|---|---|
| Apply migrations (any environment) | `scripts/migrate.sh apply` or `dotnet run --project src/InventoryManagement.API -- migrate` |
| Create a new migration (development) | `scripts/migrate.sh add <Name>` |
| Generate an idempotent SQL script for production review | `scripts/migrate.sh script` → `database/migrations.sql` |

Migrations only add or alter schema; the initializer never drops or recreates a database. For tightly controlled production environments set `Database__AutoMigrate=false` and apply the reviewed SQL script with `psql` before starting the new version.

# Production deployment

1. Build: `dotnet publish src/InventoryManagement.API -c Release -o publish` and `cd frontend && npm ci && npm run build && cp -r dist ../publish/wwwroot`.
2. Configure environment variables (`ASPNETCORE_ENVIRONMENT=Production`, `DB_*`, `APP_DATA_PATH` on persistent storage, optionally `JWT_SECRET`, `Cors__Origins__0`).
3. Run `dotnet InventoryManagement.API.dll migrate` once, then start `dotnet InventoryManagement.API.dll` behind a reverse proxy (Nginx / IIS / Caddy) that terminates HTTPS and forwards WebSockets for `/hubs/notifications`.
4. Back up `APP_DATA_PATH/keys` securely – it contains the licence signing key and data-protection keys used to decrypt stored SMTP / SMS secrets.
5. Schedule platform backups (Root Admin › Platform Settings) or run `scripts/db-backup.sh` from cron.

Example systemd unit:

```ini
[Unit]
Description=Inventory Management - One Solution
After=network.target postgresql.service
[Service]
WorkingDirectory=/opt/imos
ExecStart=/usr/bin/dotnet /opt/imos/InventoryManagement.API.dll
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://127.0.0.1:5080
Environment=APP_DATA_PATH=/var/lib/imos
EnvironmentFile=/etc/imos/env
Restart=always
User=imos
[Install]
WantedBy=multi-user.target
```

# Running the tests

| Suite | Command |
|---|---|
| Backend unit + integration tests (uses database `InventryMgmt_Test`, dropped and recreated each run) | `DB_PASSWORD=… dotnet test` |
| Frontend unit tests (Vitest) | `cd frontend && npm test` |
| End-to-end acceptance workflow with screenshots (requires a fresh, not-yet-installed instance started with `./run.sh`) | `cd frontend && npm run e2e` |
| Rebuild PDF documentation | `python3 docs/tools/build_docs.py` |

# Verifying the installation

* `GET http://localhost:5080/api/v1/public/health` → `{"status":"Healthy","database":true}`
* Swagger UI at `http://localhost:5080/swagger`
* Logs in `App_Data/logs/api-YYYYMMDD.log`
