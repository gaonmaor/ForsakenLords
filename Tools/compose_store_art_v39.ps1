Add-Type -AssemblyName System.Drawing

$srcPath = "c:\projects\ForsakenLords\store_kit\itch\key_art_v39_16x9.jpg"
$uiArtOut = "c:\projects\ForsakenLords\Assets\Sprites\ui\title_key_art_16x9.jpg"
$coverOut = "c:\projects\ForsakenLords\store_kit\itch\forsaken_lords_cover_630x500.png"
$bannerOut = "c:\projects\ForsakenLords\store_kit\itch\forsaken_lords_banner_920x430.png"

$src = [System.Drawing.Bitmap]::FromFile($srcPath)

function Save-Jpeg($bmp, $path, $quality) {
    $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' } | Select-Object -First 1
    $ep = New-Object System.Drawing.Imaging.EncoderParameters(1)
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, [long]$quality)
    $bmp.Save($path, $codec, $ep)
}

function Draw-Covered($g, $img, $tw, $th, $biasX) {
    $sr = $img.Width / [double]$img.Height
    $tr = $tw / [double]$th
    if ($sr -gt $tr) {
        $ch = $img.Height
        $cw = [int]($img.Height * $tr)
        $cx = [int](($img.Width - $cw) * $biasX)
        $cy = 0
    } else {
        $cw = $img.Width
        $ch = [int]($img.Width / $tr)
        $cx = 0
        $cy = [int](($img.Height - $ch) * 0.5)
    }
    $g.DrawImage($img, (New-Object System.Drawing.Rectangle(0, 0, $tw, $th)), (New-Object System.Drawing.Rectangle($cx, $cy, $cw, $ch)), [System.Drawing.GraphicsUnit]::Pixel)
}

function New-TitleFont($size, $style) {
    foreach ($famName in @("Cinzel", "Trajan Pro", "Palatino Linotype", "Georgia")) {
        try {
            $f = New-Object System.Drawing.Font($famName, [float]$size, $style, [System.Drawing.GraphicsUnit]::Pixel)
            if ($f.Name -ieq $famName) { return $f }
            $f.Dispose()
        } catch {}
    }
    return New-Object System.Drawing.Font("Georgia", [float]$size, $style, [System.Drawing.GraphicsUnit]::Pixel)
}

function New-SubFont($size, $style) {
    foreach ($famName in @("Segoe UI", "Trebuchet MS", "Arial")) {
        try {
            $f = New-Object System.Drawing.Font($famName, [float]$size, $style, [System.Drawing.GraphicsUnit]::Pixel)
            if ($f.Name -ieq $famName) { return $f }
            $f.Dispose()
        } catch {}
    }
    return New-Object System.Drawing.Font("Arial", [float]$size, $style, [System.Drawing.GraphicsUnit]::Pixel)
}

function Draw-ShadowedCenteredText($g, $text, $font, $y, $w, $color) {
    $sf = New-Object System.Drawing.StringFormat
    $sf.Alignment = [System.Drawing.StringAlignment]::Center
    $sf.LineAlignment = [System.Drawing.StringAlignment]::Near
    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 4, 5, 10))
    foreach ($off in @(@(-2,2),@(2,2),@(0,3),@(-1,-1),@(1,-1))) {
        $g.DrawString($text, $font, $shadowBrush, (New-Object System.Drawing.RectangleF($off[0], ($y + $off[1]), $w, 120)), $sf)
    }
    $mainBrush = New-Object System.Drawing.SolidBrush($color)
    $g.DrawString($text, $font, $mainBrush, (New-Object System.Drawing.RectangleF(0, $y, $w, 120)), $sf)
    $shadowBrush.Dispose(); $mainBrush.Dispose(); $sf.Dispose()
}

# 1. In-game 1600x900 Title Backdrop
$uiBmp = New-Object System.Drawing.Bitmap(1600, 900)
$ug = [System.Drawing.Graphics]::FromImage($uiBmp)
$ug.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$ug.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
Draw-Covered $ug $src 1600 900 0.5
$ug.Dispose()
Save-Jpeg $uiBmp $uiArtOut 91
$uiBmp.Dispose()
Write-Host "Wrote $uiArtOut ($((Get-Item $uiArtOut).Length) B)"

# 2. itch.io Cover 630x500 (focus on dragon + citadel + overhive!)
$covBmp = New-Object System.Drawing.Bitmap(630, 500)
$cg = [System.Drawing.Graphics]::FromImage($covBmp)
$cg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$cg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$cg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
Draw-Covered $cg $src 630 500 0.72
# Top and bottom atmospheric vignettes
$topGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point(0,0)), (New-Object System.Drawing.Point(0,95)), [System.Drawing.Color]::FromArgb(145,5,7,14), [System.Drawing.Color]::FromArgb(0,5,7,14))
$cg.FillRectangle($topGrad, 0, 0, 630, 94); $topGrad.Dispose()
$botGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point(0,305)), (New-Object System.Drawing.Point(0,502)), [System.Drawing.Color]::FromArgb(0,5,7,14), [System.Drawing.Color]::FromArgb(238,6,8,16))
$cg.FillRectangle($botGrad, 0, 306, 630, 194); $botGrad.Dispose()
# Gold rim accent line
$pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180,235,190,82), 1.5)
$cg.DrawLine($pen, 110, 443, 520, 443); $pen.Dispose()

$tFontC = New-TitleFont 46 ([System.Drawing.FontStyle]::Bold)
$sFontC = New-SubFont 14 ([System.Drawing.FontStyle]::Bold)
$kFontC = New-SubFont 12 ([System.Drawing.FontStyle]::Regular)
Draw-ShadowedCenteredText $cg "FORSAKEN LORDS" $tFontC 388 630 ([System.Drawing.Color]::FromArgb(255,248,214,108))
Draw-ShadowedCenteredText $cg "IRON CROWN  VS  XENO HIVE" $sFontC 451 630 ([System.Drawing.Color]::FromArgb(255,142,226,255))
Draw-ShadowedCenteredText $cg "WONKY WOLF GAMES  •  TOUCH-FIRST RTS" $kFontC 472 630 ([System.Drawing.Color]::FromArgb(235,220,224,232))
$tFontC.Dispose(); $sFontC.Dispose(); $kFontC.Dispose(); $cg.Dispose()
$covBmp.Save($coverOut, [System.Drawing.Imaging.ImageFormat]::Png)
$covBmp.Dispose()
Write-Host "Wrote $coverOut ($((Get-Item $coverOut).Length) B)"

# 3. itch.io Banner 920x430 (show full citadel + dragon + overhive sweep!)
$banBmp = New-Object System.Drawing.Bitmap(920, 430)
$bg = [System.Drawing.Graphics]::FromImage($banBmp)
$bg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$bg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$bg.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
Draw-Covered $bg $src 920 430 0.72
$lGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point(0,0)), (New-Object System.Drawing.Point(440,0)), [System.Drawing.Color]::FromArgb(235,6,8,16), [System.Drawing.Color]::FromArgb(0,6,8,16))
$bg.FillRectangle($lGrad, 0, 0, 438, 430); $lGrad.Dispose()
$bGrad = New-Object System.Drawing.Drawing2D.LinearGradientBrush((New-Object System.Drawing.Point(0,335)), (New-Object System.Drawing.Point(0,432)), [System.Drawing.Color]::FromArgb(0,5,7,14), [System.Drawing.Color]::FromArgb(175,5,7,14))
$bg.FillRectangle($bGrad, 0, 336, 920, 94); $bGrad.Dispose()

$sfL = New-Object System.Drawing.StringFormat
$sfL.Alignment = [System.Drawing.StringAlignment]::Near
$tagF = New-SubFont 12 ([System.Drawing.FontStyle]::Bold)
$banTitleF = New-TitleFont 40 ([System.Drawing.FontStyle]::Bold)
$banSubF = New-TitleFont 16 ([System.Drawing.FontStyle]::Regular)
$banTagF = New-SubFont 13 ([System.Drawing.FontStyle]::Bold)
$shB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(225,0,0,0))
$goldB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,248,214,108))
$cyanB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255,134,224,255))
$ivoB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245,232,226,208))

$bg.DrawString("WONKY WOLF GAMES", $tagF, $shB, 37, 133, $sfL)
$bg.DrawString("WONKY WOLF GAMES", $tagF, $cyanB, 36, 132, $sfL)
$bg.DrawString("FORSAKEN`nLORDS", $banTitleF, $shB, 38, 157, $sfL)
$bg.DrawString("FORSAKEN`nLORDS", $banTitleF, $goldB, 36, 155, $sfL)
$penB = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(200,235,190,82), 2)
$bg.DrawLine($penB, 36, 268, 252, 268); $penB.Dispose()
$bg.DrawString("CHRONICLES OF THE`nSHATTERED CROWN", $banSubF, $shB, 37, 281, $sfL)
$bg.DrawString("CHRONICLES OF THE`nSHATTERED CROWN", $banSubF, $ivoB, 36, 280, $sfL)
$bg.DrawString("IRON CROWN  •  XENO HIVE  •  DRAGONS", $banTagF, $shB, 37, 338, $sfL)
$bg.DrawString("IRON CROWN  •  XENO HIVE  •  DRAGONS", $banTagF, $goldB, 36, 337, $sfL)

$tagF.Dispose(); $banTitleF.Dispose(); $banSubF.Dispose(); $banTagF.Dispose()
$shB.Dispose(); $goldB.Dispose(); $cyanB.Dispose(); $ivoB.Dispose(); $sfL.Dispose()
$bg.Dispose()
$banBmp.Save($bannerOut, [System.Drawing.Imaging.ImageFormat]::Png)
$banBmp.Dispose()
Write-Host "Wrote $bannerOut ($((Get-Item $bannerOut).Length) B)"

$src.Dispose()
