@echo off
setlocal
cd /d "%~dp0"
set "PATH=C:\Program Files\Git\cmd;%PATH%"

echo ============================================================================
echo   Forsaken Lords — GitHub Repository Setup ^& Push (github.com/gaonmaor/ForsakenLords)
echo ============================================================================
echo.
echo Step 1: Opening GitHub with "ForsakenLords" pre-filled...
echo         Click the green "Create repository" button on the page that opens!
echo         (Leave "Add a README file" unchecked since we already have one.)
echo.
start "" "https://github.com/new?name=ForsakenLords&description=Forsaken+Lords+-+Touch-First+Autonomous+Fantasy+RTS+by+Wonky+Wolf+Games+(Godot+4.7+.NET)"

echo Press any key AFTER you click "Create repository" on GitHub...
pause >nul

echo.
echo Step 2: Pushing main branch to https://github.com/gaonmaor/ForsakenLords.git ...
git remote set-url origin https://github.com/gaonmaor/ForsakenLords.git 2>nul || git remote add origin https://github.com/gaonmaor/ForsakenLords.git
git branch -M main
git push -u origin main

echo.
if %ERRORLEVEL% EQU 0 (
    echo ============================================================================
    echo   SUCCESS! Forsaken Lords is now live at:
    echo   https://github.com/gaonmaor/ForsakenLords
    echo ============================================================================
    start "" "https://github.com/gaonmaor/ForsakenLords"
) else (
    echo Push did not complete. Make sure you clicked "Create repository" at:
    echo   https://github.com/new?name=ForsakenLords
    echo and try running push_to_github.bat again!
)
pause
