@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Publish_Atbara_GIS_Output.ps1"
if errorlevel 1 (
  echo.
  echo PUBLISH FAILED. Read the message above.
) else (
  echo.
  echo PUBLISH COMPLETE.
)
echo.
pause
