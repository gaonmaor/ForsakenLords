param(
    [Parameter(Mandatory=$true)][string]$InputPath,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [int]$TargetSize = 256,
    [double]$PadFraction = 0.06
)

Add-Type -AssemblyName System.Drawing
$code = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class SpriteProcessor
{
    public static string Process(string inputPath, string outputPath, int targetSize, double padFraction)
    {
        using (var orig = new Bitmap(inputPath))
        {
        int w = orig.Width;
        int h = orig.Height;
        using (var src = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
        using (var g = Graphics.FromImage(src))
        {
            g.DrawImage(orig, 0, 0, w, h);
        }

        var rect = new Rectangle(0, 0, w, h);
        var data = src.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        byte[] buf = new byte[stride * h];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        bool[] isBg = new bool[w * h];
        bool[] visited = new bool[w * h];
        var q = new Queue<int>();

        Func<int, bool> isNearWhite = idx =>
        {
            int o = idx * 4;
            int b = buf[o], gVal = buf[o + 1], r = buf[o + 2], a = buf[o + 3];
            if (a < 16) return true;
            int mx = Math.Max(r, Math.Max(gVal, b));
            int mn = Math.Min(r, Math.Min(gVal, b));
            return r >= 224 && gVal >= 224 && b >= 224 && (mx - mn) <= 32;
        };

        Action<int, int> tryPush = (x, y) =>
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            int idx = y * w + x;
            if (visited[idx]) return;
            if (isNearWhite(idx))
            {
                visited[idx] = true;
                isBg[idx] = true;
                q.Enqueue(idx);
            }
        };

        for (int x = 0; x < w; x++) { tryPush(x, 0); tryPush(x, h - 1); }
        for (int y = 0; y < h; y++) { tryPush(0, y); tryPush(w - 1, y); }

        while (q.Count > 0)
        {
            int idx = q.Dequeue();
            int x = idx % w;
            int y = idx / w;
            tryPush(x + 1, y);
            tryPush(x - 1, y);
            tryPush(x, y + 1);
            tryPush(x, y - 1);
        }

        // Clear connected background pixels
        for (int i = 0; i < w * h; i++)
        {
            if (isBg[i])
            {
                int o = i * 4;
                buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
            }
        }

        // Soft alpha transition & white-halo decontamination for 1px border fringe
        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                int idx = y * w + x;
                if (isBg[idx]) continue;
                bool touchesBg = isBg[idx - 1] || isBg[idx + 1] || isBg[idx - w] || isBg[idx + w];
                if (!touchesBg) continue;
                int o = idx * 4;
                int b = buf[o], gVal = buf[o + 1], r = buf[o + 2];
                int mx = Math.Max(r, Math.Max(gVal, b));
                int mn = Math.Min(r, Math.Min(gVal, b));
                int chroma = mx - mn;
                if (r >= 198 && gVal >= 198 && b >= 198 && chroma <= 38)
                {
                    double bright = (r + gVal + b) / (3.0 * 255.0);
                    double alphaScale = Math.Max(0.0, Math.Min(1.0, (0.96 - bright) / 0.22));
                    buf[o + 3] = (byte)(buf[o + 3] * alphaScale);
                    buf[o] = (byte)Math.Max(0, b - 40);
                    buf[o + 1] = (byte)Math.Max(0, gVal - 40);
                    buf[o + 2] = (byte)Math.Max(0, r - 40);
                }
            }
        }

        // Compute tight bounding box of non-transparent subject
        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int o = (y * w + x) * 4;
                if (buf[o + 3] > 20)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        src.UnlockBits(data);

        if (maxX <= minX || maxY <= minY)
            throw new InvalidOperationException("No opaque foreground pixels found in " + inputPath);

        int cropW = maxX - minX + 1;
        int cropH = maxY - minY + 1;
        int maxDim = Math.Max(cropW, cropH);
        float inner = (float)(targetSize * (1.0 - 2.0 * padFraction));
        float scale = inner / maxDim;
        float drawW = cropW * scale;
        float drawH = cropH * scale;
        float drawX = (targetSize - drawW) * 0.5f;
        float drawY = (targetSize - drawH) * 0.5f;

        using (var outBmp = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb))
        {
        using (var g = Graphics.FromImage(outBmp))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src,
                new RectangleF(drawX, drawY, drawW, drawH),
                new RectangleF(minX, minY, cropW, cropH),
                GraphicsUnit.Pixel);
        }

        // Validate transparency & subject coverage
        var outData = outBmp.LockBits(new Rectangle(0, 0, targetSize, targetSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] obuf = new byte[outData.Stride * targetSize];
        Marshal.Copy(outData.Scan0, obuf, 0, obuf.Length);
        outBmp.UnlockBits(outData);

        long total = targetSize * targetSize;
        long transCount = 0, opaqCount = 0;
        for (int i = 0; i < total; i++)
        {
            byte a = obuf[i * 4 + 3];
            if (a < 16) transCount++;
            else if (a > 200) opaqCount++;
        }

        string dir = System.IO.Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
        outBmp.Save(outputPath, ImageFormat.Png);

        double tp = transCount * 100.0 / total;
        double op = opaqCount * 100.0 / total;
        return string.Format("{0}: {1}x{2} trans={3:F1}% opaque={4:F1}%", System.IO.Path.GetFileName(outputPath), targetSize, targetSize, tp, op);
        }
        }
        }
    }
}
"@

Add-Type -TypeDefinition $code -ReferencedAssemblies "System.Drawing"
$result = [SpriteProcessor]::Process($InputPath, $OutputPath, $TargetSize, $PadFraction)
Write-Output $result
