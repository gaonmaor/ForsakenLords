param()
$ErrorActionPreference = "Stop"

# Reuse MagentaSpriteKeyer from key_sprint12_sprites.ps1 by loading only its Add-Type block
$srcScript = Get-Content -Raw "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1"
$marker = '$art = '
$idx = $srcScript.IndexOf($marker)
if ($idx -lt 0) { throw "Could not find marker in key_sprint12_sprites.ps1" }
$typeBlock = $srcScript.Substring(0, $idx)
Invoke-Expression $typeBlock

$rawDir = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v37_raw"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$bDir = "c:\projects\ForsakenLords\Assets\Sprites\buildings"

$jobs = @(
    @{ Base = "xeno_brood_queen_raw"; Dst = Join-Path $uDir "unit_xeno_brood_queen.png" },
    @{ Base = "xeno_leviathan_raw";   Dst = Join-Path $uDir "unit_xeno_leviathan.png" },
    @{ Base = "xeno_spore_cannon_raw"; Dst = Join-Path $bDir "bld_xeno_spore_cannon.png" },
    @{ Base = "xeno_abyssal_den_raw";  Dst = Join-Path $bDir "bld_xeno_abyssal_den.png" }
)

foreach ($j in $jobs) {
    $src = Get-ChildItem -Path $rawDir -Filter "$($j.Base).*" | Select-Object -First 1
    if (-not $src) { throw "Missing raw sprite for $($j.Base) in $rawDir" }
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src.FullName, $j.Dst, 256)
    Write-Host "KEYED MAGENTA: $($j.Dst) ($([math]::Round((Get-Item $j.Dst).Length/1024,1)) KB)"
}
