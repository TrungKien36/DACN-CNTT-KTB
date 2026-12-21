@echo off
setlocal
cd /d "%~dp0\..\.."
dotnet test EnglishFun.sln
if errorlevel 1 (
  echo FAIL: Check the errors above.
) else (
  echo PASS: All automated MVC tests passed.
)
pause
