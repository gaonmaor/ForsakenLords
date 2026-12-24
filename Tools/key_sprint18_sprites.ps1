param()
$ErrorActionPreference = "Stop"

# Reuse MagentaSpriteKeyer from key_sprint12_sprites.ps1
$baseCode = Get-Content "c:\projects\ForsakenLords\Tools\key_sprint12_sprites.ps1" -Raw
$idx = $baseCode.IndexOf('$art =')
if ($idx -gt 0) { $baseCode = $baseCode.Substring(0, $idx) }
Invoke-Expression $baseCode

$art = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$tDir = "c:\projects\ForsakenLords\Assets\Sprites\tiles"

# 1. Resize 2 seamless opaque volcanic tiles to 512x512 PNG
function Resize-OpaqueTile([string]$src, [string]$dst, [int]$sz) {
    $bmp = [System.Drawing.Bitmap]::FromFile($src)
    try {
        $out = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = [System.Drawing.Graphics]::FromImage($out)
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.DrawImage($bmp, 0, 0, $sz, $sz)
        $g.Dispose()
        $out.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png)
        $out.Dispose()
    } finally { $bmp.Dispose() }
}

Resize-OpaqueTile (Join-Path $art "obsidian_basalt_terrain_tile_1798094030740.jpg") (Join-Path $tDir "tile_volcanic_rock.png") 512
Write-Host "TILE OK: tile_volcanic_rock.png"
Resize-OpaqueTile (Join-Path $art "lava_terrain_tile_1798094026067.jpg") (Join-Path $tDir "tile_lava.png") 512
Write-Host "TILE OK: tile_lava.png"

# 2. Magenta-key all 6 Sprint 18 unit sprites (border flood-fill + interior pure-magenta pocket clear + de-spill)
$pairs = @(
    @("spore_lurker_burrowed_sprite_1798094023946.jpg", "unit_xeno_spore_lurker_burrowed.png"),
    @("bile_bomber_back_3q_1798094056778.jpg", "unit_xeno_bile_bomber_back.png"),
    @("sunlance_knight_attack_1798094031420.jpg", "unit_sunlance_attack.png"),
    @("ironbreaker_berserker_attack_1798094024063.jpg", "unit_ironbreaker_attack.png"),
    @("arbalest_crossbowman_attack_1798094031245.jpg", "unit_arbalest_attack.png"),
    @("pyromancer_warlock_cast_1798094032990.jpg", "unit_pyromancer_cast.png")
)
foreach ($p in $pairs) {
    $src = Join-Path $art $p[0]
    $dst = Join-Path $uDir $p[1]
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src, $dst, 256)
    Write-Host "KEYED MAGENTA: $($p[1]) ($([math]::Round((Get-Item $dst).Length/1024,1)) KB)"
}
