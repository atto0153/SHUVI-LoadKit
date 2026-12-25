@echo off
setlocal
if not exist "%~dp0FieldKit\SHUVI_LoadKit.exe" (
 echo Build on the owner PC first using BuildUSB.cmd. This launcher never downloads or installs anything.
 pause
 exit /b 1
)
start "" "%~dp0FieldKit\SHUVI_LoadKit.exe"
