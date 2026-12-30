$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$AppVersion = "0.1.0"
if (Test-Path "$ProjectDir\project.godot") {
    $projTxt = Get-Content "$ProjectDir\project.godot" -Raw
    if ($projTxt -match 'config/version="([^"]+)"') { $AppVersion = $Matches[1].Trim() }
}
$VerSuffix = if ($AppVersion -match '^v') { $AppVersion } else { "v$AppVersion" }

$RealSdk    = "$env:LOCALAPPDATA\dotnet-sdk-10"
$ShortSdk   = "$env:USERPROFILE\d10"
$ShortCache = "$env:USERPROFILE\ec"
$ShortTmp   = "$env:USERPROFILE\t"

if (-not (Test-Path "$RealSdk\dotnet.exe")) {
    throw ".NET 10 SDK not found at $RealSdk. Install .NET 10 + 'dotnet workload install wasm-tools'."
}
if (-not (Test-Path $ShortSdk)) {
    New-Item -ItemType Junction -Path $ShortSdk -Target $RealSdk | Out-Null
}
New-Item -ItemType Directory -Force -Path $ShortCache, $ShortTmp, "$ProjectDir\dist", "$ProjectDir\ForsakenLords.web\wwwroot" | Out-Null

$prebuiltCache = Get-ChildItem "$ShortSdk\packs\Microsoft.NET.Runtime.Emscripten.*.Cache.win-x64\*\tools\emscripten\cache" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($prebuiltCache -and -not (Test-Path "$ShortCache\sysroot")) {
    Copy-Item "$($prebuiltCache.FullName)\*" $ShortCache -Recurse -Force
}

$env:DOTNET_ROOT = $ShortSdk
$env:PATH        = "$ShortSdk;$env:PATH"
$env:EM_CACHE    = $ShortCache
$env:TEMP        = $ShortTmp
$env:TMP         = $ShortTmp

Write-Host "============================================================================" -ForegroundColor Cyan
Write-Host "  Forsaken Lords $VerSuffix — WebAssembly (HTML5) Build Pipeline" -ForegroundColor Cyan
Write-Host "============================================================================" -ForegroundColor Cyan

Copy-Item "$ProjectDir\Assets\Sprites\ui\wonky_wolf_logo.png" "$ProjectDir\ForsakenLords.web\wwwroot\wonky_wolf_splash.png" -Force
Copy-Item "$ProjectDir\icon.png" "$ProjectDir\ForsakenLords.web\wwwroot\favicon.png" -Force

$sfxCount = (Get-ChildItem "$ProjectDir\Assets\Audio\Sfx\*.wav" -ErrorAction SilentlyContinue).Count
$musCount = (Get-ChildItem "$ProjectDir\Assets\Audio\Music\*.ogg" -ErrorAction SilentlyContinue).Count
$ambCount = (Get-ChildItem "$ProjectDir\Assets\Audio\Ambience\*.ogg" -ErrorAction SilentlyContinue).Count
$voiCount = (Get-ChildItem "$ProjectDir\Assets\Audio\Voices\*.ogg" -ErrorAction SilentlyContinue).Count
Write-Host "[0/2] Staging browser-native Web Audio assets ($sfxCount WAV SFX + $musCount MP3 music + $ambCount MP3 ambience + $voiCount MP3 voices)..." -ForegroundColor Yellow
$webAudioRoot  = "$ProjectDir\ForsakenLords.web\wwwroot\audio"
$webSfxDir     = "$webAudioRoot\sfx"
$webMusicDir   = "$webAudioRoot\music"
$webAmbDir     = "$webAudioRoot\ambience"
$webVoiceDir   = "$webAudioRoot\voices"
New-Item -ItemType Directory -Force -Path $webSfxDir, $webMusicDir, $webAmbDir, $webVoiceDir | Out-Null

# Copy 32 uncompressed 16-bit PCM WAV SFX (zero QOA, universal browser decode)
Get-ChildItem "$ProjectDir\Assets\Audio\Sfx\*.wav" | ForEach-Object {
    Copy-Item $_.FullName (Join-Path $webSfxDir $_.Name) -Force
}

# Locate FFmpeg to transcode 4 OGG music tracks to universal 128 kbps stereo MP3
$ffmpegPath = "$env:LOCALAPPDATA\android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
if (-not (Test-Path $ffmpegPath)) {
    $cmd = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($cmd) { $ffmpegPath = $cmd.Source } else { $ffmpegPath = $null }
}
if (-not $ffmpegPath -or -not (Test-Path $ffmpegPath)) {
    throw "FFmpeg not found! Required to transcode music OGG tracks to MP3 for WebAssembly."
}

Get-ChildItem "$ProjectDir\Assets\Audio\Music\*.ogg" | ForEach-Object {
    $mp3Out = Join-Path $webMusicDir ($_.BaseName + ".mp3")
    if ((-not (Test-Path $mp3Out)) -or ((Get-Item $mp3Out).LastWriteTimeUtc -lt $_.LastWriteTimeUtc)) {
        Write-Host "  Transcoding $($_.Name) -> $($_.BaseName).mp3 (128k 44.1kHz stereo)..." -ForegroundColor DarkCyan
        & $ffmpegPath -y -loglevel error -i $_.FullName -codec:a libmp3lame -b:a 128k -ar 44100 -ac 2 $mp3Out
        if ($LASTEXITCODE -ne 0) { throw "FFmpeg failed transcoding $($_.Name) (exit $LASTEXITCODE)" }
    }
}

# Transcode all ambient biome OGG loops to universal 96 kbps stereo MP3
if (Test-Path "$ProjectDir\Assets\Audio\Ambience") {
    Get-ChildItem "$ProjectDir\Assets\Audio\Ambience\*.ogg" | ForEach-Object {
        $mp3Out = Join-Path $webAmbDir ($_.BaseName + ".mp3")
        if ((-not (Test-Path $mp3Out)) -or ((Get-Item $mp3Out).LastWriteTimeUtc -lt $_.LastWriteTimeUtc)) {
            Write-Host "  Transcoding ambience $($_.Name) -> $($_.BaseName).mp3 (96k stereo)..." -ForegroundColor DarkCyan
            & $ffmpegPath -y -loglevel error -i $_.FullName -codec:a libmp3lame -b:a 96k -ar 44100 -ac 2 $mp3Out
            if ($LASTEXITCODE -ne 0) { throw "FFmpeg failed transcoding ambience $($_.Name) (exit $LASTEXITCODE)" }
        }
    }
}

# Transcode Warcraft-style character voice lines to compact universal 64k mono MP3 & prune orphan MP3s
if (Test-Path "$ProjectDir\Assets\Audio\Voices") {
    $validVoices = @{}
    Get-ChildItem "$ProjectDir\Assets\Audio\Voices\*.ogg" | ForEach-Object {
        $validVoices[$_.BaseName + ".mp3"] = $true
        $mp3Out = Join-Path $webVoiceDir ($_.BaseName + ".mp3")
        if ((-not (Test-Path $mp3Out)) -or ((Get-Item $mp3Out).LastWriteTimeUtc -lt $_.LastWriteTimeUtc)) {
            & $ffmpegPath -y -loglevel error -i $_.FullName -codec:a libmp3lame -b:a 64k -ar 22050 -ac 1 $mp3Out
            if ($LASTEXITCODE -ne 0) { throw "FFmpeg failed transcoding voice $($_.Name) (exit $LASTEXITCODE)" }
        }
    }
    Get-ChildItem "$webVoiceDir\*.mp3" -ErrorAction SilentlyContinue | ForEach-Object {
        if (-not $validVoices.ContainsKey($_.Name)) { Remove-Item $_.FullName -Force }
    }
}

Write-Host "[1/2] Publishing ForsakenLords.web (Release AOT, single-threaded browser-wasm)..." -ForegroundColor Yellow
$csprojPath = "$ProjectDir\ForsakenLords.csproj"
$csprojOriginal = Get-Content $csprojPath -Raw
$godotEditor = "$env:USERPROFILE\Downloads\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
$publishArgs = @("publish", "$ProjectDir\ForsakenLords.web\ForsakenLords.web.csproj", "-c", "Release", "-p:TwoDogWeb=true")
if (Test-Path $godotEditor) {
    $publishArgs += "-p:GodotEditor=$godotEditor"
}
try {
    & "$ShortSdk\dotnet.exe" @publishArgs
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish ForsakenLords.web failed (exit $LASTEXITCODE)" }
} finally {
    Set-Content -Path $csprojPath -Value $csprojOriginal -NoNewline
    Remove-Item "$ProjectDir\ForsakenLords.csproj.old" -Force -ErrorAction SilentlyContinue
}

Write-Host "[2/2] Staging clean HTML5 bundle & packing POSIX-slash ZIP..." -ForegroundColor Yellow
$appBundle = "$ProjectDir\ForsakenLords.web\AppBundle"
$stageDir  = "$ProjectDir\dist\web_stage"
$outZip    = "$ProjectDir\dist\ForsakenLords_${VerSuffix}_Web_HTML5.zip"
$latestZip = "$ProjectDir\dist\ForsakenLords_Web_HTML5.zip"

if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

foreach ($f in (Get-ChildItem $appBundle -Recurse -File)) {
    if ($f.Name -eq ".stamp" -or $f.Name -eq ".gdignore" -or $f.Extension -eq ".import") { continue }
    if ($f.Extension -in ".gz", ".br") {
        $orig = $f.FullName.Substring(0, $f.FullName.Length - $f.Extension.Length)
        if (Test-Path $orig) { continue }
    }
    $rel = $f.FullName.Substring($appBundle.Length).TrimStart('\')
    # Skip flattened duplicate .mp3/.wav at AppBundle root — index.html fetches strictly from audio/...
    if ((-not $rel.Contains('\')) -and ($f.Extension -in ".mp3", ".wav")) { continue }
    $dst = Join-Path $stageDir $rel
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    Copy-Item $f.FullName $dst -Force
}

Write-Host "  Mirroring fresh wwwroot/audio into AppBundle and web_stage..." -ForegroundColor DarkCyan
New-Item -ItemType Directory -Force -Path "$appBundle\audio", "$stageDir\audio" | Out-Null
Copy-Item "$webAudioRoot\*" "$appBundle\audio" -Recurse -Force
Copy-Item "$webAudioRoot\*" "$stageDir\audio" -Recurse -Force

$py = (Get-ChildItem "$ShortSdk\packs\Microsoft.NET.Runtime.Emscripten.*.Python.win-x64\*\tools\python.exe" -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
if (-not $py) { $py = "python" }

$pyScript = @"
import os, zipfile, shutil
stage = r'$stageDir'
out_zip = r'$outZip'
latest_zip = r'$latestZip'
with zipfile.ZipFile(out_zip, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
    for root, dirs, files in os.walk(stage):
        for fn in sorted(files):
            full = os.path.join(root, fn)
            rel = os.path.relpath(full, stage).replace(os.sep, '/')
            zf.write(full, arcname=rel)
shutil.copy2(out_zip, latest_zip)
with zipfile.ZipFile(out_zip, 'r') as zf:
    names = zf.namelist()
    assert not any('\\' in n for n in names), 'Backslashes found in ZIP!'
    assert 'index.html' in names and '_framework/dotnet.js' in names and 'godot.pck' in names
    for m in ('music_title', 'music_peacetime', 'music_night', 'music_battle', 'music_xeno'):
        assert f'audio/music/{m}.mp3' in names, f'Missing audio/music/{m}.mp3 in ZIP!'
    assert 'audio/sfx/sfx_sword_hit_1.wav' in names and 'audio/sfx/sfx_select_unit.wav' in names, 'Missing core SFX wavs in ZIP!'
    music_count = sum(1 for n in names if n.startswith('audio/music/') and n.endswith('.mp3'))
    amb_count = sum(1 for n in names if n.startswith('audio/ambience/') and n.endswith('.mp3'))
    sfx_count = sum(1 for n in names if n.startswith('audio/sfx/') and n.endswith('.wav'))
    voice_count = sum(1 for n in names if n.startswith('audio/voices/') and n.endswith('.mp3'))
    assert music_count >= 20, f'Expected >= 20 music mp3s in ZIP, found {music_count}'
    assert amb_count >= 5, f'Expected >= 5 ambience mp3s in ZIP, found {amb_count}'
    assert sfx_count >= 76, f'Expected >= 76 SFX wavs in ZIP, found {sfx_count}'
    assert voice_count >= 487, f'Expected >= 487 voice mp3s in ZIP, found {voice_count}'
    for arc in ('m', 'x'):
        for n in range(1, 9):
            assert f'audio/voices/brief_{arc}{n}.mp3' in names, f'Missing audio/voices/brief_{arc}{n}.mp3 in ZIP!'
    assert len(names) < 1000, f'ZIP has {len(names)} files — exceeds itch.io 1000-file limit!'
    print(f'Verified POSIX ZIP: {len(names)} files ({sfx_count} SFX wavs + {music_count} music mp3s + {amb_count} ambience mp3s + {voice_count} voice mp3s), {os.path.getsize(out_zip)/(1024*1024):.2f} MB')
"@
& $py -c $pyScript
if ($LASTEXITCODE -ne 0) { throw "POSIX ZIP packaging failed!" }

Write-Host "SUCCESS! HTML5 ZIP ready at: $outZip" -ForegroundColor Green
