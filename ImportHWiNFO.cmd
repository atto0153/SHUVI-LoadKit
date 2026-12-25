@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -File "%~dp0ImportHWiNFO.ps1"
if errorlevel 1 echo Import failed. See README.
pause
