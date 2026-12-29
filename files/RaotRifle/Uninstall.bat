@echo off
REM RaotRifle - uninstaller. Removes the mod and restores the original files.
cd /d "%~dp0.."
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1" %* & exit /b
