param()
$ErrorActionPreference = "Stop"

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class MagentaSpriteKeyer
{
    public static void ProcessMagentaKeyed(string srcPath, string dstPath, int outSize)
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

                // Flood-fill strictly from all 4 borders through flat #FF00FF magenta pixels
                // Preserves dark purple/indigo Xeno chitin cleanly.
                bool[] visited = new bool[w * h];
                bool[] isBg = new bool[w * h];
                var q = new Queue<int>();

                Func<int, int, bool> isMagentaBg = (px, py) =>
                {
                    int idx = py * stride + px * 4;
                    int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                    return r >= 180 && b >= 180 && gr <= 105 && Math.Abs(r - b) <= 75;
                };

                for (int x = 0; x < w; x++)
                {
                    if (isMagentaBg(x, 0)) { visited[x] = true; q.Enqueue(x); }
                    int bi = (h - 1) * w + x;
                    if (isMagentaBg(x, h - 1)) { visited[bi] = true; q.Enqueue(bi); }
                }
                for (int y = 0; y < h; y++)
                {
                    int li = y * w;
                    if (!visited[li] && isMagentaBg(0, y)) { visited[li] = true; q.Enqueue(li); }
                    int ri = y * w + (w - 1);
                    if (!visited[ri] && isMagentaBg(w - 1, y)) { visited[ri] = true; q.Enqueue(ri); }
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
                        if (isMagentaBg(nx, ny))
                        {
                            visited[ni] = true;
                            q.Enqueue(ni);
                        }
                    }
                }

                // Also clear enclosed pure-magenta (#FF00FF) pockets trapped between legs/spines!
                // No Xeno chitin pixel is near-saturated neon magenta (R>=205, B>=205, G<=65).
                Func<int, int, bool> isPureMagentaInterior = (px, py) =>
                {
                    int idx = py * stride + px * 4;
                    int b = buf[idx], gr = buf[idx + 1], r = buf[idx + 2];
                    return r >= 205 && b >= 205 && gr <= 65 && Math.Abs(r - b) <= 45;
                };
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int pi = y * w + x;
                        if (!isBg[pi] && isPureMagentaInterior(x, y))
                        {
                            // Flood-fill out from this pure-magenta pocket using slightly looser threshold
                            visited[pi] = true;
                            q.Enqueue(pi);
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
                                    if (visited[ni] || isBg[ni]) continue;
                                    if (isMagentaBg(nx, ny))
                                    {
                                        visited[ni] = true;
                                        q.Enqueue(ni);
                                    }
                                }
                            }
                        }
                    }
                }

                // Clear bg and feather/de-spill 1-2px magenta fringe touching background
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
                            if (r > 135 && b > 135 && gr < 115 && (r - gr) > 50 && (b - gr) > 50)
                            {
                                float spill = Math.Min(1f, ((r - gr) + (b - gr)) / 320f);
                                buf[idx + 3] = (byte)Math.Max(0, (int)((1f - spill * 0.78f) * 255f));
                                int target = Math.Min(gr + 25, 110);
                                buf[idx] = (byte)(b * (1f - spill * 0.65f) + target * (spill * 0.65f));
                                buf[idx + 2] = (byte)(r * (1f - spill * 0.65f) + target * (spill * 0.65f));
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

                // Second subtle de-spill pass on pixels touching transparent edge
                byte[] copy = (byte[])buf.Clone();
                for (int y = 1; y < h - 1; y++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = y * stride + x * 4;
                        if (copy[idx + 3] == 0) continue;
                        bool nearTrans =
                            copy[idx - 4 + 3] < 90 || copy[idx + 4 + 3] < 90 ||
                            copy[idx - stride + 3] < 90 || copy[idx + stride + 3] < 90;
                        if (!nearTrans) continue;
                        int b = copy[idx], gr = copy[idx + 1], r = copy[idx + 2];
                        if (r > 125 && b > 125 && gr < 105 && (r - gr) > 48 && (b - gr) > 48)
                        {
                            float m = Math.Min(1f, ((r - gr) + (b - gr)) / 360f);
                            int t = Math.Min(gr + 20, 95);
                            buf[idx] = (byte)(b * (1f - m * 0.55f) + t * (m * 0.55f));
                            buf[idx + 2] = (byte)(r * (1f - m * 0.55f) + t * (m * 0.55f));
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
                int side = Math.Max(cw, ch);
                int pad = Math.Max(4, (int)Math.Round(side * 0.08));
                int box = side + pad * 2;

                using (var sq = new Bitmap(box, box, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(sq))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    int ox = (box - cw) / 2;
                    int oy = (box - ch) / 2;
                    g.DrawImage(argb, new Rectangle(ox, oy, cw, ch), new Rectangle(minX, minY, cw, ch), GraphicsUnit.Pixel);

                    using (var outBmp = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
                    using (var g2 = Graphics.FromImage(outBmp))
                    {
                        g2.Clear(Color.Transparent);
                        g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g2.SmoothingMode = SmoothingMode.HighQuality;
                        g2.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g2.DrawImage(sq, 0, 0, outSize, outSize);
                        outBmp.Save(dstPath, ImageFormat.Png);
                    }
                }
            }
        }
    }
}
"@

$art = "C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445"
$uDir = "c:\projects\ForsakenLords\Assets\Sprites\units"

$pairs = @(
    @("bile_bomber_sprite_v3_1798070309654.jpg", "unit_xeno_bile_bomber.png"),
    @("spore_lurker_sprite_v3_1798070328218.jpg", "unit_xeno_spore_lurker.png"),
    @("xeno_drone_back_4legs_1798070339925.jpg", "unit_xeno_drone_back.png"),
    @("scytheling_back_3_4_v3_1798070298633.jpg", "unit_xeno_scytheling_back.png"),
    @("acid_spitter_back_34_sprite_1798070261883.jpg", "unit_xeno_spitter_back.png"),
    @("ravager_back_sprite_1798070263572.jpg", "unit_xeno_ravager_back.png")
)
foreach ($p in $pairs) {
    $src = Join-Path $art $p[0]
    $dst = Join-Path $uDir $p[1]
    [MagentaSpriteKeyer]::ProcessMagentaKeyed($src, $dst, 256)
    Write-Host "KEYED MAGENTA: $($p[1]) ($([math]::Round((Get-Item $dst).Length/1024,1)) KB)"
}
