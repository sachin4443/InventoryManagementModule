# Inventory Management – One Solution : one-command launcher (Windows PowerShell / PowerShell 7)
# Usage: .\run.ps1          development mode (API + Vite dev server)
#        .\run.ps1 -Prod    build the frontend into the API and run a single production process
param([switch]$Prod)
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $Root
function Ok($m) { Write-Host "✓ $m" -ForegroundColor Green }
function Info($m) { Write-Host "▶ $m" -ForegroundColor Cyan }
function Fail($m) { Write-Host "✗ $m" -ForegroundColor Red; exit 1 }

# 1. Configuration (.env)
if (Test-Path .env) {
  Get-Content .env | Where-Object { $_ -match '^\s*[^#].*=' } | ForEach-Object {
    $k, $v = $_ -split '=', 2; [Environment]::SetEnvironmentVariable($k.Trim(), $v.Trim(), 'Process')
  }
} else { Info ".env not found – using defaults (copy .env.example to .env)" }
$DbHost = if ($env:DB_HOST) { $env:DB_HOST } else { 'localhost' }
$DbPort = if ($env:DB_PORT) { [int]$env:DB_PORT } else { 5431 }
if (-not $env:DB_NAME) { $env:DB_NAME = 'InventryMgmt' }
if (-not $env:DB_USER) { $env:DB_USER = 'postgres' }
$env:DB_HOST = $DbHost; $env:DB_PORT = "$DbPort"
$ApiPort = if ($env:API_PORT) { [int]$env:API_PORT } else { 5080 }
$FePort = if ($env:FRONTEND_PORT) { [int]$env:FRONTEND_PORT } else { 5173 }
$env:App__DataPath = if ($env:APP_DATA_PATH) { $env:APP_DATA_PATH } else { Join-Path $Root 'App_Data' }
if ($env:JWT_SECRET) { $env:Jwt__Secret = $env:JWT_SECRET }
if (-not $env:ASPNETCORE_ENVIRONMENT) { $env:ASPNETCORE_ENVIRONMENT = 'Development' }

# 2. Prerequisites
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Fail ".NET SDK not found. Install .NET 10 SDK: https://dotnet.microsoft.com/download" }
if (-not ((dotnet --list-sdks) -match '^10\.')) { Fail ".NET 10 SDK is required." }
Ok ".NET $(dotnet --version)"
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Fail "Node.js not found. Install Node.js 20+: https://nodejs.org" }
if ([int](node -p "process.versions.node.split('.')[0]") -lt 20) { Fail "Node.js 20+ required (found $(node -v))" }
if (-not (Get-Command npm -ErrorAction SilentlyContinue)) { Fail "npm not found" }
Ok "Node $(node -v)"

# 3. PostgreSQL connectivity
try { $c = New-Object Net.Sockets.TcpClient; $c.Connect($DbHost, $DbPort); $c.Close(); Ok "PostgreSQL reachable at ${DbHost}:${DbPort}" }
catch { Fail "PostgreSQL is not reachable at ${DbHost}:${DbPort}. Start PostgreSQL or fix DB_HOST/DB_PORT in .env" }

# 4. Ports
function PortFree($p) { try { $l = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $p); $l.Start(); $l.Stop(); $true } catch { $false } }
while (-not (PortFree $ApiPort)) { Info "Port $ApiPort busy – trying $($ApiPort+1)"; $ApiPort++ }
while (-not (PortFree $FePort)) { Info "Port $FePort busy – trying $($FePort+1)"; $FePort++ }

# 5. Build + database
Info "Building backend…"
dotnet tool restore | Out-Null
dotnet build src/InventoryManagement.API -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { Fail "Backend build failed" }
Info "Creating/migrating database and seeding system data…"
dotnet run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API -- migrate
if ($LASTEXITCODE -ne 0) { Fail "Database initialisation failed – check credentials in .env" }
Ok "Database ready"

# 6. Frontend
if (-not (Test-Path frontend/node_modules)) { Info "Installing frontend packages…"; Push-Location frontend; npm ci --no-audit --no-fund; if ($LASTEXITCODE -ne 0) { npm install --no-audit --no-fund }; Pop-Location }

$procs = @()
try {
  if ($Prod) {
    Push-Location frontend; npm run build; Pop-Location
    $www = 'src/InventoryManagement.API/wwwroot'; if (Test-Path $www) { Remove-Item $www -Recurse -Force }
    Copy-Item frontend/dist $www -Recurse
    dotnet build src/InventoryManagement.API -c Release -nologo -v q
    $env:ASPNETCORE_ENVIRONMENT = 'Production'; $env:ASPNETCORE_URLS = "http://0.0.0.0:$ApiPort"
    $procs += Start-Process dotnet -ArgumentList "run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API" -PassThru -NoNewWindow
    $AppUrl = "http://localhost:$ApiPort"
  } else {
    $env:ASPNETCORE_URLS = "http://localhost:$ApiPort"
    $procs += Start-Process dotnet -ArgumentList "run --no-build --no-launch-profile -c Release --project src/InventoryManagement.API" -PassThru -NoNewWindow
    $env:VITE_API_PROXY = "http://localhost:$ApiPort"; $env:FRONTEND_PORT = "$FePort"
    $procs += Start-Process npx.cmd -ArgumentList "vite --port $FePort --strictPort --host" -WorkingDirectory (Join-Path $Root 'frontend') -PassThru -NoNewWindow -ErrorAction SilentlyContinue
    if (-not $procs[-1]) { $procs += Start-Process npx -ArgumentList "vite --port $FePort --strictPort --host" -WorkingDirectory (Join-Path $Root 'frontend') -PassThru -NoNewWindow }
    $AppUrl = "http://localhost:$FePort"
  }
  Info "Waiting for the API…"
  for ($i = 0; $i -lt 60; $i++) { try { Invoke-WebRequest "http://localhost:$ApiPort/api/v1/public/health" -UseBasicParsing -TimeoutSec 2 | Out-Null; break } catch { Start-Sleep 1 } }
  Write-Host ""
  Ok "Inventory Management – One Solution is running"
  Write-Host "  Web application : $AppUrl"
  Write-Host "  API             : http://localhost:$ApiPort/api/v1"
  Write-Host "  Swagger         : http://localhost:$ApiPort/swagger"
  $tokenFile = Join-Path $env:App__DataPath 'setup-token.txt'
  if (Test-Path $tokenFile) { Write-Host "  First-run setup token : $(Get-Content $tokenFile)" -ForegroundColor Yellow }
  Write-Host "  Press Ctrl+C to stop."
  Wait-Process -Id ($procs | ForEach-Object { $_.Id })
} finally {
  $procs | ForEach-Object { if ($_ -and -not $_.HasExited) { Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue } }
}
