param()
$ErrorActionPreference = "Stop"

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SpriteKeyer
{
    public static void ProcessWhiteKeyed(string srcPath, string dstPath, int outSize)
    {
        using (var srcBmp = new Bitmap(srcPath))
        {
            int w = srcBmp.Width;
            int h = srcBmp.Height;
            using (var argb = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(argb))
                    g.DrawImage(srcBmp, 0, 0, w, h);

                var rect = new Rectangle(0, 0, w, h);
                var data = argb.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                int stride = data.Stride;
                byte[] buf = new byte[stride * h];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                // Flood-fill from all 4 borders through near-white neutral pixels
                bool[] visited = new bool[w * h];
                bool[] isBg = new bool[w * h];
                var q = new Queue<int>();

                Func<int, int, bool> isBgCandidate = (px, py) =>
                {
                    int idx = py * stride + px * 4;
                    int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                    int mx = Math.Max(r, Math.Max(gr, b));
                    int mn = Math.Min(r, Math.Min(gr, b));
                    int lum = (r + gr + b) / 3;
                    int sat = mx - mn;
                    return lum >= 224 && sat <= 28;
                };

                for (int x = 0; x < w; x++)
                {
                    if (isBgCandidate(x, 0)) { visited[x] = true; q.Enqueue(x); }
                    int bi = (h - 1) * w + x;
                    if (isBgCandidate(x, h - 1)) { visited[bi] = true; q.Enqueue(bi); }
                }
                for (int y = 0; y < h; y++)
                {
                    int li = y * w;
                    if (!visited[li] && isBgCandidate(0, y)) { visited[li] = true; q.Enqueue(li); }
                    int ri = y * w + (w - 1);
                    if (!visited[ri] && isBgCandidate(w - 1, y)) { visited[ri] = true; q.Enqueue(ri); }
                }

                int[] dx = { -1, 1, 0, 0 };
                int[] dy = { 0, 0, -1, 1 };
                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    isBg[cur] = true;
                    int cx = cur % w, cy = cur / w;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = cx + dx[k], ny = cy + dy[k];
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int ni = ny * w + nx;
                        if (visited[ni]) continue;
                        if (isBgCandidate(nx, ny))
                        {
                            visited[ni] = true;
                            q.Enqueue(ni);
                        }
                    }
                }

                // Clear bg and feather 1px-2px anti-aliased fringe against dark edges
                int minX = w, minY = h, maxX = 0, maxY = 0;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int pi = y * w + x;
                        int idx = y * stride + x * 4;
                        if (isBg[pi])
                        {
                            buf[idx + 3] = 0;
                            continue;
                        }
                        bool touchesBg = false;
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = x + dx[k], ny = y + dy[k];
                            if (nx >= 0 && ny >= 0 && nx < w && ny < h && isBg[ny * w + nx])
                            { touchesBg = true; break; }
                        }
                        if (touchesBg)
                        {
                            int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                            int lum = (r + gr + b) / 3;
                            int sat = Math.Max(r, Math.Max(gr, b)) - Math.Min(r, Math.Min(gr, b));
                            if (lum > 180 && sat < 45)
                            {
                                float alphaF = Math.Max(0f, Math.Min(1f, (238f - lum) / 58f));
                                buf[idx + 3] = (byte)(alphaF * 255f);
                                // De-fringe white bleed subtly
                                float dark = 0.72f;
                                buf[idx] = (byte)(b * dark);
                                buf[idx + 1] = (byte)(gr * dark);
                                buf[idx + 2] = (byte)(r * dark);
                            }
                        }
                        if (buf[idx + 3] > 24)
                        {
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
                argb.UnlockBits(data);

                if (maxX <= minX || maxY <= minY)
                {
                    minX = 0; minY = 0; maxX = w - 1; maxY = h - 1;
                }
                int cw = maxX - minX + 1;
                int ch = maxY - minY + 1;
                int side = (int)(Math.Max(cw, ch) * 1.08f);
                int padX = (side - cw) / 2;
                int padY = (side - ch) / 2;

                using (var sq = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(sq))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    float scale = outSize / (float)side;
                    g.DrawImage(argb,
                        new RectangleF(padX * scale, padY * scale, cw * scale, ch * scale),
                        new RectangleF(minX, minY, cw, ch),
                        GraphicsUnit.Pixel);
                    sq.Save(dstPath, ImageFormat.Png);
                }
            }
        }
    }
}
"@

$art = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"
$bDir = "c:\projects\ForsakenLords\Assets\Sprites\buildings"

$units = @(
    @("xenomorph_drone_sprite_1798066642831.jpg", "unit_xeno_drone.png"),
    @("scytheling_sprite_1798066642966.jpg", "unit_xeno_scytheling.png"),
    @("acid_spitter_sprite_1798066708307.jpg", "unit_xeno_spitter.png"),
    @("ravager_biotank_sprite_1798066641839.jpg", "unit_xeno_ravager.png"),
    @("brood_mutalisk_sprite_1798066640457.jpg", "unit_xeno_mutalisk.png"),
    @("xeno_cerebrate_hive_lord_sprite_1798066640283.jpg", "unit_xeno_cerebrate.png")
)
foreach ($pair in $units) {
    $src = Join-Path $art $pair[0]
    $dst = Join-Path $uDir $pair[1]
    [SpriteKeyer]::ProcessWhiteKeyed($src, $dst, 256)
    Write-Host "KEYED UNIT: $($pair[1]) ($([math]::Round((Get-Item $dst).Length/1024,1)) KB)"
}

$bldgs = @(
    @("xeno_overhive_sprite_refined_1798066699090.jpg", "bld_xeno_overhive.png"),
    @("brood_pit_sprite_1798066670553.jpg", "bld_xeno_brood_pit.png"),
    @("alien_spawning_pool_sprite_1798066674085.jpg", "bld_xeno_spawning_pool.png"),
    @("alien_spore_nest_sprite_1798066678166.jpg", "bld_xeno_spore_nest.png"),
    @("alien_spine_crawler_turret_1798066672461.jpg", "bld_xeno_spine_crawler.png"),
    @("alien_bio_spire_sprite_v2_1798066689544.jpg", "bld_xeno_bio_spire.png"),
    @("evolution_chamber_sprite_1798066671434.jpg", "bld_xeno_evo_chamber.png")
)
foreach ($pair in $bldgs) {
    $src = Join-Path $art $pair[0]
    $dst = Join-Path $bDir $pair[1]
    [SpriteKeyer]::ProcessWhiteKeyed($src, $dst, 384)
    Write-Host "KEYED BLDG: $($pair[1]) ($([math]::Round((Get-Item $dst).Length/1024,1)) KB)"
}
