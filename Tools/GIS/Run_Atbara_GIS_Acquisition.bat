@echo off
setlocal
title Heavy Haulers - Import existing Atbara GIS package
for %%I in ("%~dp0..\..") do set "PROJECT_ROOT=%%~fI"
set "PYTHON=%USERPROFILE%\miniforge3\python.exe"

if not exist "%PYTHON%" (
    echo Miniforge Python was not found at:
    echo %PYTHON%
    echo Install Miniforge or update the PYTHON path in this file.
    pause
    exit /b 1
)

if not exist "%PROJECT_ROOT%\Tools\GIS\prepare_atbara_region.py" (
    echo GIS script not found. Run this file from the Heavy-Haulers repository.
    pause
    exit /b 1
)

echo Select your existing AtbaraGIS_Handoff ZIP file.
echo This importer will NOT download the FABDEM bundle or OSM data.
echo.
for /f "usebackq delims=" %%F in (`powershell -NoProfile -STA -Command "Add-Type -AssemblyName System.Windows.Forms; $d=New-Object System.Windows.Forms.OpenFileDialog; $d.Title='Select existing AtbaraGIS_Handoff.zip'; $d.Filter='ZIP archives (*.zip)|*.zip'; $d.Multiselect=$false; if($d.ShowDialog() -eq 'OK'){[Console]::Write($d.FileName)}"`) do set "HANDOFF_ZIP=%%F"

if not defined HANDOFF_ZIP (
    echo No file selected. Nothing was downloaded or changed.
    pause
    exit /b 1
)

cd /d "%PROJECT_ROOT%"
"%PYTHON%" "Tools\GIS\prepare_atbara_region.py" --handoff-zip "%HANDOFF_ZIP%"
if errorlevel 1 goto failed

echo.
echo SUCCESS: Existing local GIS package imported.
echo Prepared files: %PROJECT_ROOT%\Temp\AtbaraGIS\processed
echo No downloads were performed.
pause
exit /b 0

:failed
echo.
echo GIS import failed. No automatic download fallback was attempted.
pause
exit /b 1
