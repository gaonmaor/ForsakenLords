@echo off
setlocal
REM Builds and launches Forsaken Lords with Godot 4.7.2 (.NET / C#)

cd /d "%~dp0"
set "DOTNET_ROOT=%LOCALAPPDATA%\dotnet-sdk-build"
set "PATH=%DOTNET_ROOT%;%PATH%"
set "GODOT=%USERPROFILE%\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"

if exist "%DOTNET_ROOT%\dotnet.exe" (
    echo Building Forsaken Lords...
    "%DOTNET_ROOT%\dotnet.exe" build ForsakenLords.csproj -c Debug --nologo -v q
    if %ERRORLEVEL% NEQ 0 (
        echo Build failed! Fix compilation errors before launching.
        pause
        exit /b 1
    )
) else (
    where dotnet >nul 2>nul
    if %ERRORLEVEL% EQU 0 (
        echo Building Forsaken Lords...
        dotnet build ForsakenLords.csproj -c Debug --nologo -v q
        if %ERRORLEVEL% NEQ 0 (
            echo Build failed! Fix compilation errors before launching.
            pause
            exit /b 1
        )
    )
)

if not exist "%GODOT%" (
    echo Could not find Godot executable at:
    echo   %GODOT%
    echo Please update the GODOT path in run.bat if you moved Godot.
    pause
    exit /b 1
)

if /I "%~1"=="editor" (
    start "" "%GODOT%" --editor --path .
) else (
    start "" "%GODOT%" --path .
)
