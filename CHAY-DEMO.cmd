@echo off
cd /d "%~dp0"
if not exist "client\node_modules\next\package.json" (
  call npm.cmd run setup
  if errorlevel 1 goto end
)
call npm.cmd run demo
:end
pause
