@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build_web_release.ps1" %*
if %ERRORLEVEL% NEQ 0 pause
