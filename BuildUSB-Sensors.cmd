@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"
echo OWNER PC ONLY - optional CPU sensor build, requires .NET 10 SDK.
echo Driver installation is NOT performed by this build.
pause
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BuildUSB.ps1" -WithSensors %*
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo BUILD FAILED - do not take an incomplete package to the customer.
pause
exit /b %RESULT%
