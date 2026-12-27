$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$DotnetRoot = "$env:LOCALAPPDATA\dotnet-sdk-build"
if (Test-Path "$DotnetRoot\dotnet.exe") {
    $env:DOTNET_ROOT = $DotnetRoot
    $env:PATH = "$DotnetRoot;$env:PATH"
}
$env:UseSharedCompilation = "false"
$env:MSBUILDDISABLENODEREUSE = "1"

$GodotExe = if ($env:GODOT_EXE -and (Test-Path $env:GODOT_EXE)) {
    $env:GODOT_EXE
} else {
    "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
}
if (-not (Test-Path $GodotExe)) {
    $GodotExe = "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
}
if (-not (Test-Path $GodotExe)) {
    throw "Godot 4.7.2 .NET executable not found."
}

$AppVersion = "0.1.0"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

$StageDir = "$ProjectDir\dist\win\ForsakenLords"
if (Test-Path "$ProjectDir\dist\win") { Remove-Item "$ProjectDir\dist\win" -Recurse -Force }
New-Item -ItemType Directory -Path $StageDir -Force | Out-Null

Write-Host "[1/3] Running C# core unit tests..." -ForegroundColor Cyan
dotnet run --project "$ProjectDir\Tests\ForsakenLords.Tests.csproj" --nologo
if ($LASTEXITCODE -ne 0) { throw "Unit tests failed!" }

Write-Host "[2/3] Exporting Forsaken Lords ($VerSuffix) Windows 64-bit standalone..." -ForegroundColor Cyan
$ExportOutLog = Join-Path $env:TEMP "fl_win_export_out.log"
$ExportErrLog = Join-Path $env:TEMP "fl_win_export_err.log"
if (Test-Path $ExportOutLog) { Remove-Item $ExportOutLog -Force -ErrorAction SilentlyContinue }
if (Test-Path $ExportErrLog) { Remove-Item $ExportErrLog -Force -ErrorAction SilentlyContinue }
$godotArgs = "--headless --path `"$ProjectDir`" --export-release `"Windows Desktop`" `"$StageDir\ForsakenLords.exe`""
$proc = Start-Process -FilePath $GodotExe -ArgumentList $godotArgs -PassThru -NoNewWindow -RedirectStandardOutput $ExportOutLog -RedirectStandardError $ExportErrLog
$null = $proc.Handle
$finished = $proc.WaitForExit(300000)
if (-not $finished) {
    try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch {}
    throw "Godot Windows Desktop export timed out after 5 minutes! Check $ExportOutLog / $ExportErrLog"
}
$exportExit = $proc.ExitCode
if (Test-Path $ExportOutLog) {
    Get-Content $ExportOutLog | Select-Object -Last 25 | ForEach-Object { Write-Host $_ }
}
if (Test-Path $ExportErrLog) {
    Get-Content $ExportErrLog | Where-Object { $_ -notmatch 'shutdown_adb_on_exit|_EDITOR_GET' } | Select-Object -Last 20 | ForEach-Object { Write-Host $_ }
}
if ($exportExit -ne 0) { throw "Godot Windows Desktop export failed with exit code $exportExit" }
if (-not (Test-Path "$StageDir\data_ForsakenLords_windows_x86_64\ForsakenLords.dll")) {
    throw "Export missing data_ForsakenLords_windows_x86_64\ForsakenLords.dll! Check C# Release build errors."
}

Write-Host "[3/3] Packaging standalone ZIP..." -ForegroundColor Cyan
$DataDir = "$StageDir\data_ForsakenLords_windows_x86_64"
if (Test-Path $DataDir) {
    Get-ChildItem -Path $DataDir -Filter "*.pdb" -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force -ErrorAction SilentlyContinue
    $DumpExe = Join-Path $DataDir "createdump.exe"
    if (Test-Path $DumpExe) { Remove-Item $DumpExe -Force -ErrorAction SilentlyContinue }
}
$ZipVer = "$ProjectDir\dist\ForsakenLords_${VerSuffix}_Win64.zip"
$ZipLatest = "$ProjectDir\dist\ForsakenLords_Win64.zip"
if (Test-Path $ZipVer) { Remove-Item $ZipVer -Force }
if (Test-Path $ZipLatest) { Remove-Item $ZipLatest -Force }

Compress-Archive -Path "$StageDir\*" -DestinationPath $ZipVer -CompressionLevel Optimal
Copy-Item $ZipVer $ZipLatest -Force

$sizeBytes = (Get-Item $ZipVer).Length
$sizeMb = [Math]::Round($sizeBytes / 1MB, 2)
Write-Host "SUCCESS! Built: $ZipVer ($sizeMb MiB / $sizeBytes bytes)" -ForegroundColor Green
