param()
$ErrorActionPreference = "Stop"

$srcScript = Get-Content -Raw "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1"
$marker = '$art = '
$idx = $srcScript.IndexOf($marker)
if ($idx -lt 0) { throw "Could not find marker in key_sprint12_sprites.ps1" }
Invoke-Expression $srcScript.Substring(0, $idx)

$rawDir = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\v46_raw"
$uiDir = "c:\projects\ForsakenLords\Assets\Sprites\ui"

$jobs = @(
    @{ Base = "icon_relic_tome_strength_raw";  Dst = Join-Path $uiDir "icon_relic_tome_strength.png" },
    @{ Base = "icon_relic_tome_wisdom_raw";    Dst = Join-Path $uiDir "icon_relic_tome_wisdom.png" },
    @{ Base = "icon_relic_tome_fortitude_raw"; Dst = Join-Path $uiDir "icon_relic_tome_fortitude.png" },
    @{ Base = "icon_relic_boots_swift_raw";    Dst = Join-Path $uiDir "icon_relic_boots_swift.png" },
    @{ Base = "icon_relic_cloak_shadows_raw";  Dst = Join-Path $uiDir "icon_relic_cloak_shadows.png" },
    @{ Base = "icon_relic_runeblade_raw";      Dst = Join-Path $uiDir "icon_relic_runeblade.png" },
    @{ Base = "icon_relic_void_core_raw";      Dst = Join-Path $uiDir "icon_relic_void_core.png" },
    @{ Base = "icon_relic_mana_crystal_raw";   Dst = Join-Path $uiDir "icon_relic_mana_crystal.png" },
    @{ Base = "icon_relic_warhorn_raw";        Dst = Join-Path $uiDir "icon_relic_warhorn.png" },
    @{ Base = "icon_relic_scroll_prot_raw";    Dst = Join-Path $uiDir "icon_relic_scroll_prot.png" },
    @{ Base = "icon_item_salve_raw";           Dst = Join-Path $uiDir "icon_item_salve.png" },
    @{ Base = "icon_item_portal_raw";          Dst = Join-Path $uiDir "icon_item_portal.png" }
)

foreach ($j in $jobs) {
    $src = Get-ChildItem -Path $rawDir -Filter "$($j.Base).*" | Select-Object -First 1
    if (-not $src) { throw "Missing raw icon for $($j.Base) in $rawDir" }
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src.FullName, $j.Dst, 256)
    Write-Host "KEYED ICON: $($j.Dst) ($([math]::Round((Get-Item $j.Dst).Length/1024,1)) KB)"
}
