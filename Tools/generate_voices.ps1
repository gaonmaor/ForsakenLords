$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
Set-Location $ProjectDir

# Resolve GEMINI_API_KEY from Process -> User -> Machine env (NEVER print or log it!)
$key = [Environment]::GetEnvironmentVariable("GEMINI_API_KEY", "Process")
if ([string]::IsNullOrWhiteSpace($key)) { $key = [Environment]::GetEnvironmentVariable("GEMINI_API_KEY", "User") }
if ([string]::IsNullOrWhiteSpace($key)) { $key = [Environment]::GetEnvironmentVariable("GEMINI_API_KEY", "Machine") }
if ([string]::IsNullOrWhiteSpace($key)) {
    throw "GEMINI_API_KEY not found in Process/User/Machine environment variables."
}
$env:GEMINI_API_KEY = $key

$py = $null
$candPy = @(
    "$env:LOCALAPPDATA\Programs\Python\Python312\python.exe",
    "C:\Program Files\Python312\python.exe"
)
foreach ($c in $candPy) { if (Test-Path $c) { $py = $c; break } }
if (-not $py) {
    $cmdPy = Get-Command python -ErrorAction SilentlyContinue
    if ($cmdPy -and $cmdPy.Source -notmatch 'WindowsApps') { $py = $cmdPy.Source }
}
if (-not $py) {
    $py = (Get-ChildItem "$env:USERPROFILE\d10\packs\Microsoft.NET.Runtime.Emscripten.*.Python.win-x64\*\tools\python.exe" -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
}
if (-not $py) { throw "Python not found on system or under $env:USERPROFILE\d10\packs." }

$ff = "$env:LOCALAPPDATA\android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
if (-not (Test-Path $ff)) {
    $cmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($cmd) { $ff = $cmd.Source } else { throw "FFmpeg not found." }
}

& $py "$ProjectDir\Tools\GenerateVoices.py" --script "$ProjectDir\Tools\voice_script.json" --out-dir "$ProjectDir\Assets\Audio\Voices" --ffmpeg $ff @args
exit $LASTEXITCODE
