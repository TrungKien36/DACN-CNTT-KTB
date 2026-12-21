@echo off
cd /d "%~dp0\..\.."
powershell.exe -NoProfile -File "%~dp0KET-NOI-SQLSERVER.ps1"
