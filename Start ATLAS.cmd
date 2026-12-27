@echo off
rem Opens ATLAS. If it is already open, this brings its cockpit back.
cd /d "%~dp0"
if not exist "dist\v2\AtlasSpatial.exe" (echo ATLAS is not built yet. Run setup.ps1 first. & pause & exit /b 1)
tasklist /fi "imagename eq Atlas.exe" | find /i "Atlas.exe" >nul && "dist\app\atlas-cli.exe" quit >nul
start "" "dist\v2\AtlasSpatial.exe"
