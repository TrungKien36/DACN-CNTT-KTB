@echo off
setlocal
cd /d "%~dp0\..\.."
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Install .NET 10 SDK or Visual Studio with ASP.NET and web development.
  pause
  exit /b 1
)
echo EnglishFun MVC - SQL Server mode. Keep this window open.
echo Open http://localhost:5080 after the server starts.
dotnet run --project EnglishFun.Web --launch-profile "SQL Server"
if errorlevel 1 echo STOP: SQL Server mode failed. Keep the error above and share it.
pause
