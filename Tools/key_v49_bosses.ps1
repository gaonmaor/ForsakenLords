param()
$ErrorActionPreference = "Stop"

$srcScript = Get-Content -Raw "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1"
$marker = '$art = '
$idx = $srcScript.IndexOf($marker)
if ($idx -lt 0) { throw "Could not find marker in key_sprint12_sprites.ps1" }
Invoke-Expression $srcScript.Substring(0, $idx)

$rawDir = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v49_raw"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"

$jobs = @(
    @{ Base = "unit_neutral_forest_golem_attack_raw"; Dst = Join-Path $uDir "unit_neutral_forest_golem_attack.png" },
    @{ Base = "unit_neutral_forest_golem_windup_raw"; Dst = Join-Path $uDir "unit_neutral_forest_golem_windup.png" },
    @{ Base = "unit_neutral_ember_drake_breath_raw";  Dst = Join-Path $uDir "unit_neutral_ember_drake_breath.png" },
    @{ Base = "unit_neutral_ember_drake_down_raw";    Dst = Join-Path $uDir "unit_neutral_ember_drake_down.png" },
    @{ Base = "unit_neutral_void_stalker_attack_raw"; Dst = Join-Path $uDir "unit_neutral_void_stalker_attack.png" },
    @{ Base = "unit_neutral_void_stalker_phase_raw";  Dst = Join-Path $uDir "unit_neutral_void_stalker_phase.png" },
    @{ Base = "unit_neutral_bone_colossus_attack_raw";Dst = Join-Path $uDir "unit_neutral_bone_colossus_attack.png" },
    @{ Base = "unit_neutral_bone_colossus_windup_raw";Dst = Join-Path $uDir "unit_neutral_bone_colossus_windup.png" }
)

foreach ($j in $jobs) {
    $src = Get-ChildItem -Path $rawDir -Filter "$($j.Base).*" | Select-Object -First 1
    if (-not $src) { throw "Missing raw sprite for $($j.Base) in $rawDir" }
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src.FullName, $j.Dst, 256)
    Write-Host "KEYED BOSS POSE: $($j.Dst) ($([math]::Round((Get-Item $j.Dst).Length/1024,1)) KB)"
}
