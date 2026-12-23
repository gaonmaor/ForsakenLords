param()
$ErrorActionPreference = "Stop"

# Reuse SpriteKeyer class from key_xeno_sprites.ps1 by extracting the Add-Type block
$baseCode = Get-Content "c:\projects\ForsakenLords\Tools\key_xeno_sprites.ps1" -Raw
$idx = $baseCode.IndexOf('$art =')
if ($idx -gt 0) { $baseCode = $baseCode.Substring(0, $idx) }
Invoke-Expression $baseCode

$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$artMain = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445"
$artGrif = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445"

$pairs = @(
    @((Join-Path $artMain "xenomorph_drone_harvest_action_1798068739172.jpg"), "unit_xeno_drone_gather.png"),
    @((Join-Path $artMain "scytheling_attack_sprite_1798068738145.jpg"), "unit_xeno_scytheling_attack.png"),
    @((Join-Path $artMain "acid_spitter_attack_sprite_1798068736340.jpg"), "unit_xeno_spitter_attack.png"),
    @((Join-Path $artMain "ravager_attack_slam_v3_1798068779965.jpg"), "unit_xeno_ravager_attack.png"),
    @((Join-Path $artMain "brood_mutalisk_downstroke_1798068739509.jpg"), "unit_xeno_mutalisk_down.png"),
    @((Join-Path $artMain "xeno_cerebrate_hive_lord_cast_1798068737455.jpg"), "unit_xeno_cerebrate_cast.png"),
    @((Join-Path $artGrif "skyclaw_griffin_mid_downstroke_1798068737017.jpg"), "unit_griffin_fly_down.png"),
    @((Join-Path $artMain "brimstone_trebuchet_post_fire_v3_1798068779296.jpg"), "unit_trebuchet_fired.png")
)
foreach ($p in $pairs) {
    $dst = Join-Path $uDir $p[1]
    [SpriteKeyer]::ProcessWhiteKeyed($p[0], $dst, 256)
    Write-Host "KEYED ACTION: $($p[1]) ($([math]::Round((Get-Item $dst).Length/1024,1)) KB)"
}
