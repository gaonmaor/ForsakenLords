param()
$ErrorActionPreference = "Stop"

# Reuse MagentaSpriteKeyer from key_sprint12_sprites.ps1
$srcScript = Get-Content -Raw "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1"
$marker = '$art = '
$idx = $srcScript.IndexOf($marker)
if ($idx -lt 0) { throw "Could not find marker in key_sprint12_sprites.ps1" }
Invoke-Expression $srcScript.Substring(0, $idx)

$rawDir = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v38_raw"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$bDir = "c:\projects\ForsakenLords\Assets\Sprites\buildings"

$jobs = @(
    @{ Base = "bld_keep_t2_raw";               Dst = Join-Path $bDir "bld_keep_t2.png" },
    @{ Base = "bld_keep_t3_raw";               Dst = Join-Path $bDir "bld_keep_t3.png" },
    @{ Base = "bld_xeno_overhive_t2_raw";      Dst = Join-Path $bDir "bld_xeno_overhive_t2.png" },
    @{ Base = "bld_xeno_overhive_t3_raw";      Dst = Join-Path $bDir "bld_xeno_overhive_t3.png" },
    @{ Base = "bld_watchtower_frost_raw";      Dst = Join-Path $bDir "bld_watchtower_frost.png" },
    @{ Base = "bld_watchtower_cannon_raw";     Dst = Join-Path $bDir "bld_watchtower_cannon.png" },
    @{ Base = "bld_xeno_spine_venom_raw";      Dst = Join-Path $bDir "bld_xeno_spine_venom.png" },
    @{ Base = "bld_xeno_spore_plasma_raw";     Dst = Join-Path $bDir "bld_xeno_spore_plasma.png" },
    @{ Base = "unit_xeno_brood_queen_cast_raw"; Dst = Join-Path $uDir "unit_xeno_brood_queen_cast.png" },
    @{ Base = "unit_xeno_leviathan_attack_raw"; Dst = Join-Path $uDir "unit_xeno_leviathan_attack.png" }
)

foreach ($j in $jobs) {
    $src = Get-ChildItem -Path $rawDir -Filter "$($j.Base).*" | Select-Object -First 1
    if (-not $src) { throw "Missing raw sprite for $($j.Base) in $rawDir" }
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src.FullName, $j.Dst, 256)
    Write-Host "KEYED MAGENTA: $($j.Dst) ($([math]::Round((Get-Item $j.Dst).Length/1024,1)) KB)"
}
