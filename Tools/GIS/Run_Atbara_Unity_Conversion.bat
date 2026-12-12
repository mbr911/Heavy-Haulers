@echo off
setlocal
title Heavy Haulers - Atbara Unity GIS conversion
for %%I in ("%~dp0..\..") do set "PROJECT_ROOT=%%~fI"
set "CONDA_BAT=%USERPROFILE%\miniforge3\condabin\conda.bat"
if not exist "%CONDA_BAT%" (
    echo Miniforge was not found at %CONDA_BAT%
    pause
    exit /b 1
)
cd /d "%PROJECT_ROOT%"
if not exist "Temp\AtbaraGIS\processed\atbara_ad_damar_abu_saffar.gpkg" (
    echo Imported Atbara GeoPackage is missing. Run the local handoff importer first.
    pause
    exit /b 1
)
call "%CONDA_BAT%" activate heavyhaulers-gis
if errorlevel 1 goto failed
python "Tools\GIS\convert_atbara_for_unity.py"
if errorlevel 1 goto failed
echo.
echo SUCCESS: Unity GIS conversion is ready.
echo Output: %PROJECT_ROOT%\Temp\AtbaraGIS\unity_import
pause
exit /b 0
:failed
echo.
echo Conversion failed. Existing source data was not deleted.
pause
exit /b 1
