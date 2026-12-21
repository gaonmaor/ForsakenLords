@echo off
setlocal
cd /d "%~dp0"
echo ============================================================================
echo   Forsaken Lords — Unified Release Builder (Win64 + Android APK + Web HTML5)
echo   (Pass --release to also upload automatically to Google Drive)
echo ============================================================================
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build_all_releases.ps1" %*
pause
