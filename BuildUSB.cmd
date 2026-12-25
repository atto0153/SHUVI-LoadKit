@echo off
setlocal
chcp 65001 >nul
cd /d "%~dp0"
echo OWNER PC ONLY - builds an offline FieldKit folder.
echo No installation is performed. Internet is used only for official portable PresentMon files.
pause
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0BuildUSB.ps1" %*
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo BUILD FAILED - do not take an incomplete package to the customer.
pause
exit /b %RESULT%
