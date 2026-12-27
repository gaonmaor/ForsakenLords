param(
    [switch]$SideloadRelease
)
# ==============================================================================
# Forsaken Lords — Automated Android APK Builder (Godot 4.7.2 .NET)
# Reuses installed OpenJDK 17, Android SDK, debug.keystore, and Godot 4.7.2 templates.
# Outputs dist\ForsakenLords_vX.Y.Z.apk (+ dist\ForsakenLords.apk).
# ==============================================================================
$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$ToolsRoot    = "$env:LOCALAPPDATA\android-build"
$JdkRoot      = "$ToolsRoot\jdk17"
$AndroidSdk   = "$env:LOCALAPPDATA\Android\Sdk"
$TemplatesDir = "$env:APPDATA\Godot\export_templates\4.7.2.stable.mono"
$DotnetRoot   = "$env:LOCALAPPDATA\dotnet-sdk-build"
$GodotExe     = if ($env:GODOT_EXE -and (Test-Path $env:GODOT_EXE)) {
    $env:GODOT_EXE
} else {
    "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
}
if (-not (Test-Path $GodotExe)) {
    $GodotExe = "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
}
if (-not (Test-Path $GodotExe)) { throw "Godot 4.7.2 .NET executable not found." }

New-Item -ItemType Directory -Path "$ProjectDir\dist" -Force | Out-Null

$JavaHome = (Get-ChildItem -Path $JdkRoot -Directory -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if (-not $JavaHome -or -not (Test-Path "$JavaHome\bin\java.exe")) { throw "OpenJDK 17 not found under $JdkRoot" }
if (-not (Test-Path "$AndroidSdk\platforms")) { throw "Android SDK not found at $AndroidSdk" }
if (-not (Test-Path "$TemplatesDir\android_debug.apk")) { throw "Godot 4.7.2 Android export template missing at $TemplatesDir" }

$KeystorePath = "$env:USERPROFILE\.android\debug.keystore"
if (-not (Test-Path $KeystorePath)) { throw "Debug keystore not found at $KeystorePath" }

$env:JAVA_HOME = $JavaHome
$env:ANDROID_HOME = $AndroidSdk
$env:DOTNET_ROOT = $DotnetRoot
$env:PATH = "$JavaHome\bin;$DotnetRoot;$env:PATH"
$DotnetExe = "$DotnetRoot\dotnet.exe"

$AppVersion = "0.1.0"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }
$OutApk = "$ProjectDir\dist\ForsakenLords_$VerSuffix.apk"
if (Test-Path $OutApk) { Remove-Item $OutApk -Force }

function Invoke-GodotExport {
    param([string]$ModeFlag)
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    $skipNextLine = $false
    # Stream stdout live so Godot headless export cannot deadlock PowerShell 5.1 pipe buffers.
    "`n" | & $GodotExe --headless --path $ProjectDir $ModeFlag "Android" $OutApk 2>&1 | ForEach-Object {
        $txt = "$_"
        if ($txt -match 'export/android/shutdown_adb_on_exit') { $skipNextLine = $true; return }
        if ($skipNextLine -and $txt -match '^\s*at:\s*_EDITOR_GET') { $skipNextLine = $false; return }
        $skipNextLine = $false
        Write-Host $txt
    }
    $exportExit = $LASTEXITCODE
    $ErrorActionPreference = $prevEap
    return $exportExit
}

$CsprojPath = "$ProjectDir\ForsakenLords.csproj"
$CsprojBackup = Get-Content -Path $CsprojPath -Raw
$exportExit = 1

try {
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    $net9Csproj = $CsprojBackup -replace '<TargetFramework>net8\.0</TargetFramework>', '<TargetFramework>net9.0</TargetFramework>'
    if ($net9Csproj -ne $CsprojBackup) {
        Write-Host "[APK] Temporarily targeting net9.0 in ForsakenLords.csproj for Godot 4.7.2 Android template..." -ForegroundColor DarkCyan
        [System.IO.File]::WriteAllText($CsprojPath, $net9Csproj, $utf8NoBom)
    }

    $HasReleaseKeystore = (
        -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH) -and
        (Test-Path $env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH) -and
        -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_USER) -and
        -not [string]::IsNullOrWhiteSpace($env:GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD)
    )

    if ($HasReleaseKeystore) {
        & $DotnetExe build "$CsprojPath" -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Release) failed" }
        $exportExit = Invoke-GodotExport "--export-release"
    } elseif ($SideloadRelease) {
        & $DotnetExe build "$CsprojPath" -c Release --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Release) failed" }
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_PATH = $KeystorePath
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_USER = "androiddebugkey"
        $env:GODOT_ANDROID_KEYSTORE_RELEASE_PASSWORD = "android"
        $exportExit = Invoke-GodotExport "--export-release"
    } else {
        & $DotnetExe build "$CsprojPath" -c Debug --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet build (Debug) failed" }
        $exportExit = Invoke-GodotExport "--export-debug"
    }
} finally {
    [System.IO.File]::WriteAllText($CsprojPath, $CsprojBackup, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "[APK] Restored ForsakenLords.csproj back to net8.0." -ForegroundColor DarkCyan
}

if ($exportExit -ne 0) { throw "Godot Android export failed with exit code $exportExit" }
if (-not (Test-Path $OutApk)) { throw "Expected APK was not generated at $OutApk" }

$ApkSigner = Get-ChildItem -Path "$AndroidSdk\build-tools" -Filter "apksigner.bat" -Recurse -ErrorAction SilentlyContinue | Sort-Object FullName -Descending | Select-Object -First 1
if ($ApkSigner) {
    Write-Host "Verifying APK signature via $($ApkSigner.FullName)..." -ForegroundColor Cyan
    & $ApkSigner.FullName verify --print-certs $OutApk
    if ($LASTEXITCODE -ne 0) { throw "APK signature verification failed!" }
}

Copy-Item -Path $OutApk -Destination "$ProjectDir\dist\ForsakenLords.apk" -Force
$apkMiB = [math]::Round((Get-Item $OutApk).Length / 1MB, 2)
Write-Host "SUCCESS! Android APK ready: $OutApk ($apkMiB MiB)" -ForegroundColor Green
