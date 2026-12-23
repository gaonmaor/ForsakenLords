@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish_to_itch.ps1" %*
exit /b %ERRORLEVEL%
