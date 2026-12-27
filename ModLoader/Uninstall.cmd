@echo off
setlocal
set "PSModulePath=%SystemRoot%\System32\WindowsPowerShell\v1.0\Modules"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -File "%~dp0Manage.ps1" Remove
set "result=%errorlevel%"
if not "%result%"=="0" echo Removal failed. Keep your backups and check ModLoader\README.txt.
if /i not "%~1"=="--no-pause" pause
exit /b %result%
