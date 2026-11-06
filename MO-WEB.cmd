@echo off
cd /d "%~dp0client"
if not exist "node_modules\next\package.json" (
  call npm.cmd ci
  if errorlevel 1 goto failed
)
call npm.cmd run build
if errorlevel 1 goto failed
echo Open http://localhost:3000 and choose Live API.
call npm.cmd start
goto end
:failed
echo Frontend startup failed. Keep the error message for review.
:end
pause
