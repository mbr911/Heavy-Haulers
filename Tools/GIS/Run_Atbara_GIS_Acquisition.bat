@echo off
setlocal
title Heavy Haulers - Atbara GIS preparation
for %%I in ("%~dp0..\..") do set "PROJECT_ROOT=%%~fI"
set "CONDA_BAT=%USERPROFILE%\miniforge3\condabin\conda.bat"
if not exist "%CONDA_BAT%" (
    echo Miniforge was not found at %CONDA_BAT%
    echo Install Miniforge using the setup guide, then run this file again.
    pause
    exit /b 1
)
cd /d "%PROJECT_ROOT%"
if not exist "Tools\GIS\prepare_atbara_region.py" (
    echo GIS script not found. Run this file from the Heavy-Haulers repository.
    pause
    exit /b 1
)
call "%CONDA_BAT%" env list | findstr /I /C:"heavyhaulers-gis" >nul
if errorlevel 1 (
    echo Creating GIS environment with Python, GDAL and Osmium Tool.
    call "%CONDA_BAT%" create -y -n heavyhaulers-gis -c conda-forge python=3.12 osmium-tool gdal
    if errorlevel 1 goto failed
)
call "%CONDA_BAT%" activate heavyhaulers-gis
if errorlevel 1 goto failed
where osmium >nul 2>nul
if errorlevel 1 goto failed
where ogr2ogr >nul 2>nul
if errorlevel 1 goto failed
where gdalbuildvrt >nul 2>nul
if errorlevel 1 goto failed
where gdal_translate >nul 2>nul
if errorlevel 1 goto failed
echo.
echo Preparing Atbara GIS from the existing Temp\AtbaraGIS\source folder. Keep this window open.
echo Existing source downloads are reused; missing inputs are downloaded automatically.
echo.
python "Tools\GIS\prepare_atbara_region.py"
if errorlevel 1 goto failed
echo.
echo SUCCESS: Atbara GIS source package is ready.
echo Output: %PROJECT_ROOT%\Temp\AtbaraGIS\processed\AtbaraGIS_Handoff.zip
echo Keep the ZIP and the full Temp\AtbaraGIS folder on this computer for the next local import step.
echo No upload is required.
pause
exit /b 0
:failed
echo.
echo GIS preparation did not finish. Keep Temp\AtbaraGIS and send a screenshot of this window.
pause
exit /b 1
