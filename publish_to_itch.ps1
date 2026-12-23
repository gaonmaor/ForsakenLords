param(
    [string]$ItchTarget = "gaonmaor/forsaken-lords",
    [switch]$SkipWindows,
    [switch]$SkipAndroid,
    [switch]$SkipWeb
)
$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path

$AppVersion = "0.1.0"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

$butlerCmd = Get-Command butler -ErrorAction SilentlyContinue
$butler = if ($butlerCmd) { $butlerCmd.Source } else { "$env:LOCALAPPDATA\butler\butler.exe" }
if (-not (Test-Path $butler)) {
    throw "butler.exe not found in PATH or $env:LOCALAPPDATA\butler\butler.exe"
}

# Read ITCH_API_KEY from Process / Machine / User env without ever echoing it
$key = $env:ITCH_API_KEY
if (-not $key) { $key = [Environment]::GetEnvironmentVariable("ITCH_API_KEY", "Machine") }
if (-not $key) { $key = [Environment]::GetEnvironmentVariable("ITCH_API_KEY", "User") }
if ($key) {
    $env:BUTLER_API_KEY = $key
    Write-Host "Using ITCH_API_KEY for butler authentication." -ForegroundColor DarkGray
} elseif (-not (Test-Path "$env:USERPROFILE\.config\itch\butler_creds")) {
    throw "ITCH_API_KEY is not set and no saved butler_creds found."
}

$pushes = @()
if (-not $SkipWindows) { $pushes += @{ Channel = "windows"; File = "$ProjectDir\dist\ForsakenLords_${VerSuffix}_Win64.zip" } }
if (-not $SkipAndroid) { $pushes += @{ Channel = "android"; File = "$ProjectDir\dist\ForsakenLords_${VerSuffix}.apk" } }
if (-not $SkipWeb)     { $pushes += @{ Channel = "html5";   File = "$ProjectDir\dist\ForsakenLords_${VerSuffix}_Web_HTML5.zip" } }

foreach ($p in $pushes) {
    if (-not (Test-Path $p.File)) {
        Write-Warning "Skipping missing file: $($p.File)"
        continue
    }
    Write-Host "  Pushing $($p.Channel): $(Split-Path -Leaf $p.File) -> ${ItchTarget}:$($p.Channel) ($AppVersion)..." -ForegroundColor Cyan
    & $butler push $p.File "${ItchTarget}:$($p.Channel)" --userversion $AppVersion
    if ($LASTEXITCODE -ne 0) { throw "butler push failed for $($p.Channel) (exit $LASTEXITCODE)" }
}

& $butler status $ItchTarget
Write-Host "itch.io publish complete for $ItchTarget ($VerSuffix)!" -ForegroundColor Green
