@echo off
setlocal
cd /d "%~dp0"
set "DOTNET_ROOT=%LOCALAPPDATA%\dotnet-sdk-build"
set "PATH=%DOTNET_ROOT%;%PATH%"
set "GODOT=%USERPROFILE%\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"

echo [RtsAiJudge] Building Forsaken Lords (Debug)...
"%DOTNET_ROOT%\dotnet.exe" build ForsakenLords.csproj -c Debug --nologo -v q
if %ERRORLEVEL% NEQ 0 exit /b 1

if not exist "%GODOT%" (
    echo Godot console executable not found at: %GODOT%
    exit /b 1
)

echo [RtsAiJudge] Launching windowed real-player playtest evaluation...
"%GODOT%" --path . -- --judge %*
echo.
echo [RtsAiJudge] Complete!
echo   Report:      %~dp0JUDGE_REPORT.md
echo   Telemetry:   %~dp0judge_output\judge_telemetry.json
echo   Screenshots: %~dp0judge_output\shots\
