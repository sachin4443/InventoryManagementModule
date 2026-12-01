@echo off
REM Inventory Management - One Solution : one-command launcher for Windows (cmd).
REM Delegates to run.ps1 so behaviour is identical. Pass -Prod for a production build.
setlocal
cd /d "%~dp0"
where pwsh >nul 2>nul
if %ERRORLEVEL%==0 (
  pwsh -NoProfile -ExecutionPolicy Bypass -File "%~dp0run.ps1" %*
) else (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0run.ps1" %*
)
endlocal
