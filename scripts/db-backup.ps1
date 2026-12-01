# PostgreSQL backup (custom format). Usage: .\scripts\db-backup.ps1 [-Out .\App_Data\backups]
param([string]$Out = ".\App_Data\backups")
Set-Location (Join-Path $PSScriptRoot '..')
if (Test-Path .env) { Get-Content .env | Where-Object { $_ -match '^\s*[^#].*=' } | ForEach-Object { $k, $v = $_ -split '=', 2; Set-Item "env:$($k.Trim())" $v.Trim() } }
New-Item -ItemType Directory -Force $Out | Out-Null
$db = if ($env:DB_NAME) { $env:DB_NAME } else { 'InventryMgmt' }
$file = Join-Path $Out "$db-$(Get-Date -Format yyyyMMdd-HHmmss).dump"
$env:PGPASSWORD = $env:DB_PASSWORD
pg_dump -h ($env:DB_HOST ?? 'localhost') -p ($env:DB_PORT ?? '5431') -U ($env:DB_USER ?? 'postgres') -d $db -F c -f $file
pg_restore --list $file | Out-Null
Write-Host "Backup written and verified: $file"
