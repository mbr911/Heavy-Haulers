@echo off
setlocal
title Heavy Haulers - Inspect Atbara GIS handoff
for %%I in ("%~dp0..\..") do set "PROJECT_ROOT=%%~fI"
set "CONDA_BAT=%USERPROFILE%\miniforge3\condabin\conda.bat"
if not exist "%CONDA_BAT%" (
    echo Miniforge was not found at %CONDA_BAT%
    pause
    exit /b 1
)
cd /d "%PROJECT_ROOT%"
if not exist "Temp\AtbaraGIS\processed\AtbaraGIS_Handoff.zip" (
    echo AtbaraGIS_Handoff.zip was not found in Temp\AtbaraGIS\processed.
    echo Keep the ZIP in that folder and run this file again.
    pause
    exit /b 1
)
call "%CONDA_BAT%" activate heavyhaulers-gis
if errorlevel 1 goto failed
python "Tools\GIS\inspect_atbara_handoff.py"
if errorlevel 1 goto failed
echo.
echo SUCCESS: Review report created at:
echo %PROJECT_ROOT%\Temp\AtbaraGIS\processed\handoff_inventory.json
echo The original ZIP and source files were not modified.
pause
exit /b 0
:failed
echo.
echo Inspection did not finish. Keep the ZIP and Temp folder unchanged.
pause
exit /b 1
