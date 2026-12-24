param()
$ErrorActionPreference = "Stop"

# Reuse MagentaSpriteKeyer from key_sprint12_sprites.ps1
$srcScript = Get-Content -Raw "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1"
$marker = '$art = '
$idx = $srcScript.IndexOf($marker)
if ($idx -lt 0) { throw "Could not find marker in key_sprint12_sprites.ps1" }
Invoke-Expression $srcScript.Substring(0, $idx)

$rawDir = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v44_raw"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$pDir = "c:\projects\ForsakenLords\Assets\Sprites\props"

$jobs = @(
    @{ Base = "unit_neutral_forest_golem_raw";  Dst = Join-Path $uDir "unit_neutral_forest_golem.png" },
    @{ Base = "unit_neutral_ember_drake_raw";   Dst = Join-Path $uDir "unit_neutral_ember_drake.png" },
    @{ Base = "unit_neutral_void_stalker_raw";  Dst = Join-Path $uDir "unit_neutral_void_stalker.png" },
    @{ Base = "unit_neutral_bone_colossus_raw"; Dst = Join-Path $uDir "unit_neutral_bone_colossus.png" },
    @{ Base = "prop_landmark_watermill_raw";    Dst = Join-Path $pDir "prop_landmark_watermill.png" },
    @{ Base = "prop_landmark_ruined_castle_raw";Dst = Join-Path $pDir "prop_landmark_ruined_castle.png" },
    @{ Base = "prop_landmark_varion_statue_raw";Dst = Join-Path $pDir "prop_landmark_varion_statue.png" },
    @{ Base = "prop_landmark_crashed_pod_raw";  Dst = Join-Path $pDir "prop_landmark_crashed_pod.png" }
)

foreach ($j in $jobs) {
    $src = Get-ChildItem -Path $rawDir -Filter "$($j.Base).*" | Select-Object -First 1
    if (-not $src) { throw "Missing raw sprite for $($j.Base) in $rawDir" }
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src.FullName, $j.Dst, 256)
    Write-Host "KEYED MAGENTA: $($j.Dst) ($([math]::Round((Get-Item $j.Dst).Length/1024,1)) KB)"
}
