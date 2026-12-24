@echo off
rem Double-click to build the setup exe (installer\Output).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Installer.ps1"
if errorlevel 1 (echo BUILD FAILED) else (explorer "%~dp0Output")
pause
