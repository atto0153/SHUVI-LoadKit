@echo off
setlocal
chcp 65001 >nul
if not exist "%~dp0FieldKit\SHUVI_LoadKit.exe" (
 echo Build first on the owner PC. BuildUSB runs the fixture self-test automatically.
 pause
 exit /b 1
)
start "" /wait "%~dp0FieldKit\SHUVI_LoadKit.exe" --self-test
set "RESULT=%ERRORLEVEL%"
set "SHUVI_TEST_PATH=%~dp0FieldKit\SelfTest-result.txt"
powershell.exe -NoProfile -Command "[Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false); Get-Content -LiteralPath $env:SHUVI_TEST_PATH -Encoding UTF8"
pause
exit /b %RESULT%
