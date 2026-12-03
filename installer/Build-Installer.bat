@echo off
rem Double-click to build the setup exe (installer\Output).
set "VER="
dir /b "%~dp0Output\*.exe" 2>nul
set /p VER=Version (vd 1.0.2): 
if not defined VER goto end
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Installer.ps1" -Version "%VER%"
if errorlevel 1 (echo BUILD FAILED) else (explorer "%~dp0Output")
:end
pause
