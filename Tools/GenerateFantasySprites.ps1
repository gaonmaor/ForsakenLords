$ErrorActionPreference = "Stop"
$ProjectDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

Add-Type -AssemblyName System.Drawing
$code = @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class FantasyArtGen
{
    static readonly Color Ink = Color.FromArgb(255, 22, 18, 20);
    static readonly Color GoldHi = Color.FromArgb(255, 252, 222, 128);
    static readonly Color GoldMid = Color.FromArgb(255, 218, 168, 56);
    static readonly Color GoldDk = Color.FromArgb(255, 134, 92, 22);
    static readonly Color SteelHi = Color.FromArgb(255, 224, 232, 242);
    static readonly Color SteelMid = Color.FromArgb(255, 136, 148, 166);
    static readonly Color SteelDk = Color.FromArgb(255, 62, 70, 84);
    static readonly Color RoyalHi = Color.FromArgb(255, 86, 148, 236);
    static readonly Color RoyalMid = Color.FromArgb(255, 42, 92, 178);
    static readonly Color RoyalDk = Color.FromArgb(255, 22, 46, 102);
    static readonly Color WoodHi = Color.FromArgb(255, 164, 112, 62);
    static readonly Color WoodMid = Color.FromArgb(255, 116, 74, 38);
    static readonly Color WoodDk = Color.FromArgb(255, 68, 40, 20);
    static readonly Color SkinHi = Color.FromArgb(255, 242, 204, 168);
    static readonly Color SkinDk = Color.FromArgb(255, 188, 138, 102);

    static Graphics Prep(Bitmap bmp)
    {
        var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.CompositingQuality = CompositingQuality.HighQuality;
        return g;
    }

    static void GradPoly(Graphics g, PointF[] pts, Color c1, Color c2, float angle = 90f, float inkW = 3.2f)
    {
        using var gp = new GraphicsPath();
        gp.AddPolygon(pts);
        var b = gp.GetBounds();
        if (b.Width < 1 || b.Height < 1) return;
        using var br = new LinearGradientBrush(b, c1, c2, angle);
        g.FillPath(br, gp);
        if (inkW > 0f) { using var p = new Pen(Ink, inkW) { LineJoin = LineJoin.Round }; g.DrawPath(p, gp); }
    }

    static void GradEllipse(Graphics g, float x, float y, float w, float h, Color c1, Color c2, float angle = 65f, float inkW = 3.0f)
    {
        var r = new RectangleF(x, y, w, h);
        using var br = new LinearGradientBrush(r, c1, c2, angle);
        g.FillEllipse(br, r);
        if (inkW > 0f) { using var p = new Pen(Ink, inkW); g.DrawEllipse(p, r); }
    }

    static void GradRoundRect(Graphics g, float x, float y, float w, float h, float rad, Color c1, Color c2, float angle = 90f, float inkW = 3.0f)
    {
        using var gp = RoundRect(x, y, w, h, rad);
        var b = gp.GetBounds();
        using var br = new LinearGradientBrush(b, c1, c2, angle);
        g.FillPath(br, gp);
        if (inkW > 0f) { using var p = new Pen(Ink, inkW) { LineJoin = LineJoin.Round }; g.DrawPath(p, gp); }
    }

    static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath();
        float d = r * 2f;
        p.AddArc(x, y, d, d, 180, 90);
        p.AddArc(x + w - d, y, d, d, 270, 90);
        p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        p.AddArc(x, y + h - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static void SaveSprite(string path, int size, Action<Graphics> draw)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Prep(bmp)) draw(g);
        bmp.Save(path, ImageFormat.Png);
    }

    public static void GenerateAll(string root)
    {
        string uDir = Path.Combine(root, "Assets", "Sprites", "units");
        string bDir = Path.Combine(root, "Assets", "Sprites", "buildings");
        string pDir = Path.Combine(root, "Assets", "Sprites", "props");

        // 1. UNITS (256x256)
        SaveSprite(Path.Combine(uDir, "unit_peasant.png"), 256, DrawPeasant);
        SaveSprite(Path.Combine(uDir, "unit_footman.png"), 256, DrawFootman);
        SaveSprite(Path.Combine(uDir, "unit_archer.png"), 256, DrawArcher);
        SaveSprite(Path.Combine(uDir, "unit_acolyte.png"), 256, DrawAcolyte);
        SaveSprite(Path.Combine(uDir, "unit_lieutenant.png"), 256, DrawLieutenant);

        // 2. BUILDINGS (384x384)
        SaveSprite(Path.Combine(bDir, "bld_keep.png"), 384, DrawKeep);
        SaveSprite(Path.Combine(bDir, "bld_hovel.png"), 384, DrawHovel);
        SaveSprite(Path.Combine(bDir, "bld_lumber_mill.png"), 384, DrawLumberMill);
        SaveSprite(Path.Combine(bDir, "bld_barracks.png"), 384, DrawBarracks);
        SaveSprite(Path.Combine(bDir, "bld_archery_range.png"), 384, DrawArcheryRange);
        SaveSprite(Path.Combine(bDir, "bld_arcane_sanctum.png"), 384, DrawArcaneSanctum);
        SaveSprite(Path.Combine(bDir, "bld_watchtower.png"), 384, DrawWatchtower);

        // 3. PROPS (256x256)
        SaveSprite(Path.Combine(pDir, "prop_pine_cluster.png"), 256, DrawPineCluster);
        SaveSprite(Path.Combine(pDir, "prop_ore_vein.png"), 256, DrawOreVein);
    }

    static void DrawPeasant(Graphics g)
    {
        // Boots
        GradRoundRect(g, 92, 186, 30, 44, 12, WoodMid, WoodDk, 90, 3.4f);
        GradRoundRect(g, 134, 188, 30, 44, 12, WoodMid, WoodDk, 90, 3.4f);
        // Satchel
        GradRoundRect(g, 62, 146, 34, 42, 8, Color.FromArgb(255, 168, 108, 52), WoodDk, 65, 3.2f);
        // Cobalt & russet tunic torso
        GradPoly(g, new[] {
            new PointF(84, 118), new PointF(172, 118), new PointF(182, 200), new PointF(74, 200)
        }, RoyalHi, RoyalDk, 55, 3.6f);
        // Tunic hem & belt
        GradRoundRect(g, 76, 160, 104, 16, 5, WoodMid, WoodDk, 90, 2.8f);
        GradRoundRect(g, 118, 158, 20, 20, 4, GoldHi, GoldDk, 45, 2.4f);
        // Shoulders/arms
        GradEllipse(g, 66, 116, 40, 56, RoyalHi, RoyalMid, 50, 3.2f);
        GradEllipse(g, 152, 112, 40, 56, RoyalHi, RoyalMid, 50, 3.2f);
        // Hands
        GradEllipse(g, 66, 158, 26, 26, SkinHi, SkinDk, 50, 2.8f);
        GradEllipse(g, 168, 140, 28, 28, SkinHi, SkinDk, 50, 2.8f);
        // Axe handle & beveled blade
        using (var pen = new Pen(Ink, 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, 174, 186, 206, 58);
        using (var pen = new Pen(WoodHi, 8.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, 174, 186, 206, 58);
        GradPoly(g, new[] {
            new PointF(192, 62), new PointF(234, 48), new PointF(238, 102), new PointF(194, 92)
        }, SteelHi, SteelDk, 35, 3.4f);
        using (var spec = new Pen(Color.FromArgb(200, 255, 255, 255), 3f))
            g.DrawLine(spec, 228, 56, 232, 92);
        // Head
        GradEllipse(g, 92, 64, 72, 68, SkinHi, SkinDk, 60, 3.4f);
        // Eyes
        g.FillEllipse(Brushes.Black, 112, 96, 8, 10);
        g.FillEllipse(Brushes.Black, 138, 96, 8, 10);
        // Wide straw hat
        GradEllipse(g, 56, 50, 144, 44, Color.FromArgb(255, 232, 192, 102), Color.FromArgb(255, 148, 108, 42), 80, 3.5f);
        GradPoly(g, new[] {
            new PointF(84, 68), new PointF(98, 28), new PointF(158, 28), new PointF(172, 68)
        }, Color.FromArgb(255, 246, 212, 126), Color.FromArgb(255, 166, 120, 48), 75, 3.5f);
        GradRoundRect(g, 88, 58, 80, 11, 4, RoyalHi, RoyalDk, 90, 2.2f);
    }

    static void DrawFootman(Graphics g)
    {
        // Armored greaves
        GradRoundRect(g, 88, 186, 32, 46, 10, SteelMid, SteelDk, 90, 3.4f);
        GradRoundRect(g, 136, 186, 32, 46, 10, SteelMid, SteelDk, 90, 3.4f);
        // Royal blue surcoat skirt
        GradPoly(g, new[] {
            new PointF(80, 152), new PointF(176, 152), new PointF(186, 210), new PointF(70, 210)
        }, RoyalHi, RoyalDk, 70, 3.5f);
        // Sword (right hand)
        GradPoly(g, new[] {
            new PointF(196, 132), new PointF(212, 132), new PointF(218, 30), new PointF(204, 14), new PointF(190, 30)
        }, SteelHi, SteelMid, 0, 3.2f);
        GradRoundRect(g, 180, 128, 48, 13, 5, GoldHi, GoldDk, 90, 2.8f);
        GradRoundRect(g, 196, 140, 16, 28, 5, WoodMid, WoodDk, 90, 2.6f);
        // Steel breastplate
        GradPoly(g, new[] {
            new PointF(80, 102), new PointF(176, 102), new PointF(168, 166), new PointF(88, 166)
        }, SteelHi, SteelDk, 60, 3.6f);
        // Gold tabard stripe
        GradPoly(g, new[] {
            new PointF(112, 104), new PointF(144, 104), new PointF(142, 166), new PointF(114, 166)
        }, RoyalHi, RoyalDk, 90, 2.2f);
        GradRoundRect(g, 82, 156, 92, 14, 5, GoldHi, GoldDk, 90, 2.5f);
        // Pauldrons
        GradEllipse(g, 56, 92, 54, 46, SteelHi, SteelDk, 50, 3.5f);
        GradEllipse(g, 148, 92, 54, 46, SteelHi, SteelDk, 50, 3.5f);
        // Great kite shield (left)
        PointF[] shOuter = {
            new PointF(34, 106), new PointF(112, 98), new PointF(118, 170), new PointF(76, 230), new PointF(30, 176)
        };
        GradPoly(g, shOuter, SteelHi, SteelDk, 45, 3.8f);
        PointF[] shInner = {
            new PointF(43, 115), new PointF(104, 109), new PointF(108, 166), new PointF(75, 214), new PointF(40, 172)
        };
        GradPoly(g, shInner, RoyalHi, RoyalDk, 55, 2.6f);
        // Gold emblem cross
        GradRoundRect(g, 68, 124, 14, 62, 3, GoldHi, GoldDk, 90, 2.0f);
        GradRoundRect(g, 50, 146, 50, 14, 3, GoldHi, GoldDk, 90, 2.0f);
        // Steel helm
        GradEllipse(g, 88, 36, 80, 74, SteelHi, SteelDk, 50, 3.8f);
        GradRoundRect(g, 98, 72, 60, 18, 6, Color.FromArgb(255, 28, 32, 42), Color.FromArgb(255, 10, 12, 16), 90, 2.4f);
        GradRoundRect(g, 122, 30, 12, 56, 4, GoldHi, GoldDk, 90, 2.2f);
        using (var spec = new Pen(Color.FromArgb(210, 255, 255, 255), 4f))
            g.DrawArc(spec, 98, 44, 48, 38, 195, 70);
    }

    static void DrawArcher(Graphics g)
    {
        Color LeafHi = Color.FromArgb(255, 84, 168, 86);
        Color LeafMid = Color.FromArgb(255, 42, 108, 52);
        Color LeafDk = Color.FromArgb(255, 22, 60, 28);

        // Quiver of arrows on back
        GradRoundRect(g, 62, 62, 26, 82, 6, WoodHi, WoodDk, 20, 3.0f);
        for (int i = 0; i < 3; i++)
        {
            float ax = 68 + i * 8;
            using (var p = new Pen(Ink, 3f)) g.DrawLine(p, ax, 62, ax - 8, 34);
            GradPoly(g, new[] { new PointF(ax - 12, 40), new PointF(ax - 8, 28), new PointF(ax - 2, 40) },
                Color.FromArgb(255, 236, 224, 192), Color.FromArgb(255, 168, 152, 118), 90, 1.5f);
        }
        // Flowing cloak
        GradPoly(g, new[] {
            new PointF(84, 96), new PointF(168, 96), new PointF(192, 218), new PointF(60, 218)
        }, LeafHi, LeafDk, 65, 3.6f);
        // Boots
        GradRoundRect(g, 92, 190, 28, 42, 10, WoodMid, WoodDk, 90, 3.2f);
        GradRoundRect(g, 134, 190, 28, 42, 10, WoodMid, WoodDk, 90, 3.2f);
        // Ranger tunic + cobalt trim
        GradPoly(g, new[] {
            new PointF(88, 110), new PointF(164, 110), new PointF(172, 192), new PointF(80, 192)
        }, LeafMid, LeafDk, 80, 3.4f);
        GradRoundRect(g, 84, 152, 84, 14, 4, RoyalHi, RoyalDk, 90, 2.5f);
        // Sculpted recurve bow (right side)
        using (var bp = new GraphicsPath())
        {
            bp.AddBezier(new PointF(168, 46), new PointF(232, 74), new PointF(234, 168), new PointF(168, 200));
            using var inkPen = new Pen(Ink, 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var woodPen = new Pen(WoodHi, 9.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawPath(inkPen, bp);
            g.DrawPath(woodPen, bp);
        }
        // Bowstring + nocked arrow
        using (var str = new Pen(Color.FromArgb(230, 244, 240, 224), 2.5f)) g.DrawLine(str, 168, 50, 168, 196);
        using (var arr = new Pen(WoodHi, 4f)) g.DrawLine(arr, 154, 124, 232, 124);
        GradPoly(g, new[] { new PointF(224, 114), new PointF(244, 124), new PointF(224, 134) }, SteelHi, SteelDk, 90, 2.2f);
        // Hooded head
        GradEllipse(g, 82, 42, 86, 80, LeafHi, LeafDk, 55, 3.6f);
        GradEllipse(g, 98, 66, 58, 54, SkinHi, SkinDk, 55, 2.8f);
        // Shadow under hood
        using (var hoodSh = new SolidBrush(Color.FromArgb(95, 10, 24, 14)))
            g.FillPie(hoodSh, 98, 64, 58, 46, 180, 180);
        g.FillEllipse(Brushes.Black, 114, 88, 7, 9);
        g.FillEllipse(Brushes.Black, 134, 88, 7, 9);
        // Pointed hood peak
        GradPoly(g, new[] { new PointF(90, 62), new PointF(126, 16), new PointF(162, 62) }, LeafHi, LeafMid, 60, 3.4f);
    }

    static void DrawAcolyte(Graphics g)
    {
        Color RobeHi = Color.FromArgb(255, 128, 86, 208);
        Color RobeMid = Color.FromArgb(255, 78, 44, 144);
        Color RobeDk = Color.FromArgb(255, 38, 18, 78);
        Color CyanGlow = Color.FromArgb(255, 92, 242, 255);

        // Staff aura behind crystal
        using (var gp = new GraphicsPath())
        {
            gp.AddEllipse(164, 14, 80, 80);
            using var pgb = new PathGradientBrush(gp)
            {
                CenterColor = Color.FromArgb(190, 120, 248, 255),
                SurroundColors = new[] { Color.FromArgb(0, 60, 180, 255) }
            };
            g.FillPath(pgb, gp);
        }
        // Flowing layered robes
        GradPoly(g, new[] {
            new PointF(84, 98), new PointF(170, 98), new PointF(196, 230), new PointF(56, 230)
        }, RobeHi, RobeDk, 75, 3.8f);
        // Gold embroidered center stole
        GradPoly(g, new[] {
            new PointF(110, 108), new PointF(146, 108), new PointF(156, 228), new PointF(100, 228)
        }, GoldHi, GoldDk, 90, 2.6f);
        // Shoulders & mantle
        GradEllipse(g, 60, 92, 136, 56, RobeHi, RobeMid, 70, 3.6f);
        // Ornate rune staff
        using (var pen = new Pen(Ink, 14f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, 188, 228, 204, 72);
        using (var pen = new Pen(GoldMid, 8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawLine(pen, 188, 228, 204, 72);
        // Faceted glowing cyan crystal
        GradPoly(g, new[] {
            new PointF(204, 24), new PointF(224, 54), new PointF(204, 84), new PointF(184, 54)
        }, Color.White, CyanGlow, 45, 3.0f);
        // Hood & glowing eyes
        GradEllipse(g, 80, 38, 94, 84, RobeHi, RobeDk, 55, 3.8f);
        GradEllipse(g, 96, 62, 62, 56, Color.FromArgb(255, 22, 14, 38), Color.FromArgb(255, 10, 6, 22), 90, 2.5f);
        g.FillEllipse(new SolidBrush(CyanGlow), 110, 84, 12, 8);
        g.FillEllipse(new SolidBrush(CyanGlow), 134, 84, 12, 8);
        GradPoly(g, new[] { new PointF(92, 56), new PointF(127, 14), new PointF(162, 56) }, RobeHi, RobeMid, 60, 3.4f);
    }

    static void DrawLieutenant(Graphics g)
    {
        // Sweeping royal blue cape
        GradPoly(g, new[] {
            new PointF(68, 96), new PointF(192, 96), new PointF(222, 228), new PointF(34, 228)
        }, RoyalHi, RoyalDk, 65, 3.8f);
        // Gold cape trim
        using (var pen = new Pen(GoldHi, 5f)) g.DrawLine(pen, 40, 222, 216, 222);
        // Boots
        GradRoundRect(g, 88, 186, 32, 46, 10, GoldMid, SteelDk, 90, 3.4f);
        GradRoundRect(g, 136, 186, 32, 46, 10, GoldMid, SteelDk, 90, 3.4f);
        // Raised hero longsword
        GradPoly(g, new[] {
            new PointF(196, 130), new PointF(216, 130), new PointF(224, 22), new PointF(206, 6), new PointF(188, 22)
        }, Color.White, SteelMid, 0, 3.4f);
        GradRoundRect(g, 176, 126, 60, 14, 5, GoldHi, GoldDk, 90, 3.0f);
        // Gilded steel plate
        GradPoly(g, new[] {
            new PointF(76, 98), new PointF(180, 98), new PointF(170, 176), new PointF(86, 176)
        }, SteelHi, SteelDk, 55, 3.8f);
        GradPoly(g, new[] {
            new PointF(110, 102), new PointF(146, 102), new PointF(144, 174), new PointF(112, 174)
        }, RoyalHi, RoyalDk, 90, 2.4f);
        GradRoundRect(g, 78, 158, 100, 16, 5, GoldHi, GoldDk, 90, 2.8f);
        // Huge gilded lion pauldrons
        GradEllipse(g, 44, 84, 62, 52, GoldHi, GoldDk, 45, 3.8f);
        GradEllipse(g, 150, 84, 62, 52, GoldHi, GoldDk, 45, 3.8f);
        // Ornate shield
        GradPoly(g, new[] {
            new PointF(28, 110), new PointF(108, 102), new PointF(114, 172), new PointF(72, 234), new PointF(24, 178)
        }, GoldHi, GoldDk, 45, 3.8f);
        GradPoly(g, new[] {
            new PointF(38, 120), new PointF(98, 114), new PointF(104, 166), new PointF(71, 214), new PointF(34, 172)
        }, RoyalHi, RoyalDk, 55, 2.4f);
        GradEllipse(g, 58, 142, 26, 26, GoldHi, GoldDk, 45, 2.2f);
        // Plumed knight helm
        GradPoly(g, new[] {
            new PointF(126, 40), new PointF(96, 8), new PointF(144, 12), new PointF(172, 34), new PointF(144, 48)
        }, Color.FromArgb(255, 242, 74, 62), Color.FromArgb(255, 142, 22, 24), 45, 3.2f);
        GradEllipse(g, 84, 34, 88, 78, SteelHi, SteelDk, 45, 3.8f);
        GradRoundRect(g, 96, 70, 64, 18, 6, Color.FromArgb(255, 28, 30, 40), Color.FromArgb(255, 10, 12, 16), 90, 2.4f);
        GradRoundRect(g, 118, 28, 20, 58, 5, GoldHi, GoldDk, 90, 2.4f);
    }

    static void DrawKeep(Graphics g)
    {
        Color StoneHi = Color.FromArgb(255, 168, 172, 182);
        Color StoneMid = Color.FromArgb(255, 112, 118, 130);
        Color StoneDk = Color.FromArgb(255, 62, 66, 78);

        // Main courtyard stone fortress body
        GradRoundRect(g, 54, 126, 276, 208, 12, StoneHi, StoneDk, 90, 4.5f);
        // Mortar lines
        using (var mp = new Pen(Color.FromArgb(80, 20, 20, 28), 2f))
        {
            for (int y = 156; y < 320; y += 28) g.DrawLine(mp, 62, y, 322, y);
        }
        // Arched oak fortress gate
        GradRoundRect(g, 148, 250, 88, 84, 36, WoodHi, WoodDk, 90, 4.0f);
        using (var iron = new Pen(SteelDk, 4f))
        {
            g.DrawLine(iron, 192, 252, 192, 334);
            g.DrawLine(iron, 152, 290, 232, 290);
        }
        // Warm gate torches
        GradEllipse(g, 126, 258, 18, 24, Color.FromArgb(255, 255, 232, 112), Color.FromArgb(255, 238, 108, 24), 90, 2f);
        GradEllipse(g, 240, 258, 18, 24, Color.FromArgb(255, 255, 232, 112), Color.FromArgb(255, 238, 108, 24), 90, 2f);
        // Vaulted central slate hall roof
        GradPoly(g, new[] {
            new PointF(108, 162), new PointF(192, 54), new PointF(276, 162), new PointF(252, 224), new PointF(132, 224)
        }, RoyalHi, RoyalDk, 65, 4.4f);
        // Gold ridge crest
        GradRoundRect(g, 184, 48, 16, 40, 5, GoldHi, GoldDk, 90, 2.8f);
        // 4 Corner crenellated towers with peaked royal blue roofs
        RectangleF[] towers = {
            new RectangleF(24, 96, 86, 140),
            new RectangleF(274, 96, 86, 140),
            new RectangleF(24, 206, 86, 144),
            new RectangleF(274, 206, 86, 144)
        };
        foreach (var tr in towers)
        {
            GradRoundRect(g, tr.X, tr.Y + 34, tr.Width, tr.Height - 34, 8, StoneHi, StoneDk, 60, 4.2f);
            // Battlements
            for (int c = 0; c < 3; c++)
                GradRoundRect(g, tr.X + 4 + c * 28, tr.Y + 24, 22, 18, 3, StoneHi, StoneMid, 90, 2.6f);
            // Peaked turret roof
            float cx = tr.X + tr.Width * 0.5f;
            GradPoly(g, new[] {
                new PointF(tr.X - 6, tr.Y + 30), new PointF(cx, tr.Y - 34), new PointF(tr.Right + 6, tr.Y + 30)
            }, RoyalHi, RoyalDk, 55, 3.8f);
            // Gold finial
            GradEllipse(g, cx - 7, tr.Y - 44, 14, 14, GoldHi, GoldDk, 45, 2.2f);
        }
        // Royal gold banners
        GradPoly(g, new[] { new PointF(132, 198), new PointF(158, 198), new PointF(158, 240), new PointF(145, 226), new PointF(132, 240) }, GoldHi, GoldDk, 90, 2.4f);
        GradPoly(g, new[] { new PointF(226, 198), new PointF(252, 198), new PointF(252, 240), new PointF(239, 226), new PointF(226, 240) }, GoldHi, GoldDk, 90, 2.4f);
    }

    static void DrawHovel(Graphics g)
    {
        Color ThatchHi = Color.FromArgb(255, 228, 178, 86);
        Color ThatchDk = Color.FromArgb(255, 138, 92, 34);
        Color Plaster = Color.FromArgb(255, 228, 214, 186);

        // Stone chimney
        GradRoundRect(g, 258, 66, 42, 118, 5, SteelMid, SteelDk, 90, 3.8f);
        // Half-timbered plaster walls
        GradRoundRect(g, 66, 176, 252, 152, 8, Plaster, Color.FromArgb(255, 162, 146, 118), 90, 4.2f);
        using (var beam = new Pen(WoodDk, 10f))
        {
            g.DrawLine(beam, 72, 232, 312, 232);
            g.DrawLine(beam, 132, 180, 132, 324);
            g.DrawLine(beam, 252, 180, 252, 324);
        }
        // Wooden door
        GradRoundRect(g, 166, 248, 52, 80, 16, WoodHi, WoodDk, 90, 3.4f);
        // Glowing warm amber windows
        GradRoundRect(g, 86, 246, 36, 36, 4, Color.FromArgb(255, 255, 232, 122), Color.FromArgb(255, 238, 142, 36), 90, 3.0f);
        GradRoundRect(g, 262, 246, 36, 36, 4, Color.FromArgb(255, 255, 232, 122), Color.FromArgb(255, 238, 142, 36), 90, 3.0f);
        // Pitched golden thatch roof
        GradPoly(g, new[] {
            new PointF(34, 198), new PointF(192, 68), new PointF(350, 198), new PointF(330, 212), new PointF(54, 212)
        }, ThatchHi, ThatchDk, 85, 4.4f);
        using (var ridge = new Pen(WoodDk, 10f)) g.DrawLine(ridge, 120, 130, 264, 130);
    }

    static void DrawLumberMill(Graphics g)
    {
        // Wooden workshop shed
        GradRoundRect(g, 58, 152, 224, 164, 8, WoodHi, WoodDk, 90, 4.2f);
        GradPoly(g, new[] {
            new PointF(34, 174), new PointF(170, 74), new PointF(302, 174)
        }, Color.FromArgb(255, 132, 84, 42), Color.FromArgb(255, 70, 42, 20), 80, 4.4f);
        // Stacked cut pine logs
        for (int r = 0; r < 2; r++)
        {
            for (int c = 0; c < 3 - r; c++)
            {
                float lx = 78 + c * 38 + r * 18;
                float ly = 264 - r * 30;
                GradRoundRect(g, lx, ly, 42, 30, 10, WoodHi, WoodDk, 90, 3.0f);
                GradEllipse(g, lx + 24, ly + 2, 22, 26, Color.FromArgb(255, 228, 188, 128), Color.FromArgb(255, 168, 124, 68), 45, 2.6f);
            }
        }
        // Gleaming toothed iron circular saw wheel
        float sx = 282, sy = 232, sr = 62;
        PointF[] teeth = new PointF[24];
        for (int i = 0; i < 24; i++)
        {
            float a = i * (float)Math.PI * 2f / 24f;
            float rad = (i % 2 == 0) ? sr + 14 : sr - 2;
            teeth[i] = new PointF(sx + (float)Math.Cos(a) * rad, sy + (float)Math.Sin(a) * rad);
        }
        GradPoly(g, teeth, SteelHi, SteelDk, 45, 3.6f);
        GradEllipse(g, sx - 18, sy - 18, 36, 36, GoldHi, GoldDk, 45, 3.0f);
    }

    static void DrawBarracks(Graphics g)
    {
        Color StoneHi = Color.FromArgb(255, 166, 168, 178);
        Color StoneDk = Color.FromArgb(255, 68, 70, 82);

        // Heavy masonry base hall
        GradRoundRect(g, 38, 168, 308, 162, 10, StoneHi, StoneDk, 90, 4.4f);
        // Steep royal blue tiled roof
        GradPoly(g, new[] {
            new PointF(22, 182), new PointF(84, 78), new PointF(300, 78), new PointF(362, 182)
        }, RoyalHi, RoyalDk, 85, 4.6f);
        // Gold ridge line
        GradRoundRect(g, 82, 70, 220, 16, 6, GoldHi, GoldDk, 90, 2.8f);
        // Iron-bound double doors
        GradRoundRect(g, 140, 232, 104, 98, 12, WoodHi, WoodDk, 90, 3.8f);
        using (var iron = new Pen(SteelDk, 4.5f)) g.DrawLine(iron, 192, 232, 192, 330);
        // Mounted gilded shields
        GradEllipse(g, 74, 212, 46, 52, GoldHi, GoldDk, 45, 3.2f);
        GradEllipse(g, 82, 220, 30, 36, RoyalHi, RoyalDk, 55, 2.0f);
        GradEllipse(g, 264, 212, 46, 52, GoldHi, GoldDk, 45, 3.2f);
        GradEllipse(g, 272, 220, 30, 36, RoyalHi, RoyalDk, 55, 2.0f);
        // Crossed steel blades above doorway
        using (var p = new Pen(SteelHi, 7f)) { g.DrawLine(p, 166, 186, 218, 224); g.DrawLine(p, 218, 186, 166, 224); }
        using (var p = new Pen(GoldHi, 5f)) { g.DrawLine(p, 182, 188, 202, 188); }
    }

    static void DrawArcheryRange(Graphics g)
    {
        Color LeafHi = Color.FromArgb(255, 84, 168, 86);
        Color LeafDk = Color.FromArgb(255, 24, 68, 34);

        // Timber pavilion floor & posts
        GradRoundRect(g, 34, 224, 316, 106, 10, Color.FromArgb(255, 164, 124, 72), WoodDk, 90, 3.8f);
        GradRoundRect(g, 48, 126, 22, 184, 4, WoodHi, WoodDk, 0, 3.2f);
        GradRoundRect(g, 196, 126, 22, 184, 4, WoodHi, WoodDk, 0, 3.2f);
        // Emerald & gold canvas awning
        GradPoly(g, new[] {
            new PointF(20, 152), new PointF(68, 72), new PointF(224, 72), new PointF(248, 152)
        }, LeafHi, LeafDk, 85, 4.4f);
        GradRoundRect(g, 24, 146, 220, 16, 4, GoldHi, GoldDk, 90, 2.6f);
        // Straw bullseye targets on right
        float[][] tgts = { new[] { 278f, 204f, 44f }, new[] { 318f, 246f, 40f } };
        foreach (var t in tgts)
        {
            float x = t[0], y = t[1], r = t[2];
            using (var leg = new Pen(WoodDk, 7f)) { g.DrawLine(leg, x - 14, y + 18, x - 24, y + 58); g.DrawLine(leg, x + 14, y + 18, x + 24, y + 58); }
            GradEllipse(g, x - r, y - r, r * 2, r * 2, Color.FromArgb(255, 240, 212, 134), Color.FromArgb(255, 178, 138, 66), 45, 3.6f);
            GradEllipse(g, x - r * 0.66f, y - r * 0.66f, r * 1.32f, r * 1.32f, Color.FromArgb(255, 228, 64, 52), Color.FromArgb(255, 148, 28, 24), 45, 2.2f);
            GradEllipse(g, x - r * 0.30f, y - r * 0.30f, r * 0.60f, r * 0.60f, GoldHi, GoldMid, 45, 1.8f);
        }
    }

    static void DrawArcaneSanctum(Graphics g)
    {
        Color StoneHi = Color.FromArgb(255, 118, 114, 152);
        Color StoneDk = Color.FromArgb(255, 42, 38, 64);
        Color CyanGlow = Color.FromArgb(255, 102, 238, 255);

        // Glowing circular stone dais
        GradEllipse(g, 38, 206, 308, 138, StoneHi, StoneDk, 90, 4.4f);
        using (var rune = new Pen(Color.FromArgb(215, 92, 228, 255), 5f))
            g.DrawEllipse(rune, 68, 224, 248, 102);
        // Arcane halo behind spire
        using (var gp = new GraphicsPath())
        {
            gp.AddEllipse(86, 18, 212, 212);
            using var pgb = new PathGradientBrush(gp)
            {
                CenterColor = Color.FromArgb(185, 108, 236, 255),
                SurroundColors = new[] { Color.FromArgb(0, 96, 68, 216) }
            };
            g.FillPath(pgb, gp);
        }
        // 4 Gothic stone buttress pillars
        PointF[][] pillars = {
            new[] { new PointF(84, 260), new PointF(108, 128), new PointF(134, 152), new PointF(118, 266) },
            new[] { new PointF(300, 260), new PointF(276, 128), new PointF(250, 152), new PointF(266, 266) },
            new[] { new PointF(118, 290), new PointF(140, 178), new PointF(160, 194), new PointF(148, 296) },
            new[] { new PointF(266, 290), new PointF(244, 178), new PointF(224, 194), new PointF(236, 296) }
        };
        foreach (var pl in pillars) GradPoly(g, pl, StoneHi, StoneDk, 65, 3.6f);
        // Floating faceted arcane crystal
        GradPoly(g, new[] {
            new PointF(192, 34), new PointF(246, 128), new PointF(192, 222), new PointF(138, 128)
        }, Color.White, CyanGlow, 45, 4.0f);
        GradPoly(g, new[] {
            new PointF(192, 34), new PointF(246, 128), new PointF(192, 134)
        }, Color.FromArgb(200, 196, 248, 255), Color.FromArgb(140, 128, 92, 242), 90, 0f);
        GradPoly(g, new[] {
            new PointF(192, 222), new PointF(138, 128), new PointF(192, 134)
        }, Color.FromArgb(160, 56, 168, 232), Color.FromArgb(200, 88, 52, 186), 90, 0f);
    }

    static void DrawWatchtower(Graphics g)
    {
        Color StoneHi = Color.FromArgb(255, 172, 176, 186);
        Color StoneDk = Color.FromArgb(255, 62, 66, 78);

        // Tapered stone tower shaft
        GradPoly(g, new[] {
            new PointF(112, 138), new PointF(272, 138), new PointF(296, 338), new PointF(88, 338)
        }, StoneHi, StoneDk, 30, 4.4f);
        // Arrow slits
        GradRoundRect(g, 182, 210, 20, 42, 6, Color.FromArgb(255, 22, 20, 28), Color.Black, 90, 2f);
        GradRoundRect(g, 182, 272, 20, 42, 6, Color.FromArgb(255, 22, 20, 28), Color.Black, 90, 2f);
        // Cantilevered wooden hoarding + stone battlements
        GradRoundRect(g, 82, 108, 220, 52, 8, WoodHi, WoodDk, 90, 4.0f);
        GradRoundRect(g, 72, 86, 240, 32, 6, StoneHi, StoneDk, 90, 4.0f);
        for (int c = 0; c < 4; c++)
            GradRoundRect(g, 76 + c * 60, 68, 42, 26, 4, StoneHi, StoneDk, 90, 3.0f);
        // Roaring fire brazier glow
        using (var gp = new GraphicsPath())
        {
            gp.AddEllipse(112, 6, 160, 128);
            using var pgb = new PathGradientBrush(gp)
            {
                CenterColor = Color.FromArgb(190, 255, 172, 48),
                SurroundColors = new[] { Color.FromArgb(0, 255, 78, 16) }
            };
            g.FillPath(pgb, gp);
        }
        GradRoundRect(g, 142, 74, 100, 28, 6, SteelDk, Color.Black, 90, 3.2f);
        GradPoly(g, new[] {
            new PointF(146, 82), new PointF(162, 34), new PointF(180, 62),
            new PointF(196, 14), new PointF(214, 58), new PointF(228, 30), new PointF(238, 82)
        }, Color.FromArgb(255, 255, 238, 118), Color.FromArgb(255, 238, 88, 22), 90, 2.8f);
    }

    static void DrawPine(Graphics g, float cx, float baseY, float w, float h, float brightness)
    {
        GradRoundRect(g, cx - w * 0.10f, baseY - h * 0.24f, w * 0.20f, h * 0.28f, 4, WoodHi, WoodDk, 0, 2.8f);
        for (int tier = 0; tier < 4; tier++)
        {
            float t = tier / 3f;
            float tw = w * (1.0f - t * 0.44f);
            float ty = baseY - h * (0.16f + tier * 0.20f);
            float th = h * (0.38f - t * 0.04f);
            Color hi = Color.FromArgb(255,
                Math.Min(255, (int)((42 + tier * 14) * brightness)),
                Math.Min(255, (int)((118 + tier * 18) * brightness)),
                Math.Min(255, (int)((54 + tier * 8) * brightness)));
            Color dk = Color.FromArgb(255,
                Math.Min(255, (int)((16 + tier * 5) * brightness)),
                Math.Min(255, (int)((54 + tier * 8) * brightness)),
                Math.Min(255, (int)((28 + tier * 4) * brightness)));
            GradPoly(g, new[] {
                new PointF(cx - tw * 0.56f, ty),
                new PointF(cx - tw * 0.28f, ty + th * 0.16f),
                new PointF(cx, ty + th * 0.22f),
                new PointF(cx + tw * 0.28f, ty + th * 0.16f),
                new PointF(cx + tw * 0.56f, ty),
                new PointF(cx, ty - th)
            }, hi, dk, 55, 3.2f);
        }
    }

    static void DrawPineCluster(Graphics g)
    {
        DrawPine(g, 82, 214, 118, 162, 0.90f);
        DrawPine(g, 174, 218, 114, 154, 0.86f);
        DrawPine(g, 128, 232, 136, 188, 1.08f);
    }

    static void DrawOreVein(Graphics g)
    {
        Color RockHi = Color.FromArgb(255, 114, 110, 124);
        Color RockDk = Color.FromArgb(255, 38, 36, 46);
        // Dark jagged basalt boulder base
        GradPoly(g, new[] {
            new PointF(30, 186), new PointF(44, 108), new PointF(108, 66), new PointF(192, 74),
            new PointF(228, 146), new PointF(214, 206), new PointF(126, 224), new PointF(46, 212)
        }, RockHi, RockDk, 50, 4.0f);
        // Secondary facet ridge
        GradPoly(g, new[] {
            new PointF(68, 182), new PointF(112, 92), new PointF(176, 110), new PointF(186, 184), new PointF(116, 204)
        }, Color.FromArgb(255, 86, 82, 96), Color.FromArgb(255, 30, 28, 36), 65, 2.4f);
        // Gleaming raw golden ore crystal spires
        GradPoly(g, new[] { new PointF(84, 148), new PointF(108, 42), new PointF(138, 86), new PointF(122, 168) }, GoldHi, GoldDk, 35, 3.2f);
        GradPoly(g, new[] { new PointF(136, 164), new PointF(176, 62), new PointF(206, 126), new PointF(172, 184) }, GoldHi, GoldDk, 45, 3.2f);
        GradPoly(g, new[] { new PointF(56, 174), new PointF(76, 106), new PointF(104, 148), new PointF(88, 192) }, GoldHi, GoldDk, 40, 3.0f);
        GradPoly(g, new[] { new PointF(112, 196), new PointF(146, 146), new PointF(168, 174), new PointF(138, 210) }, GoldHi, GoldMid, 50, 2.6f);
        // Star glints
        Action<float, float, float> star = (cx, cy, s) =>
        {
            GradPoly(g, new[] {
                new PointF(cx, cy - s), new PointF(cx + s * 0.28f, cy - s * 0.28f),
                new PointF(cx + s, cy), new PointF(cx + s * 0.28f, cy + s * 0.28f),
                new PointF(cx, cy + s), new PointF(cx - s * 0.28f, cy + s * 0.28f),
                new PointF(cx - s, cy), new PointF(cx - s * 0.28f, cy - s * 0.28f)
            }, Color.White, GoldHi, 45, 0f);
        };
        star(114, 62, 16);
        star(178, 88, 13);
        star(78, 128, 10);
    }
}
"@

Add-Type -TypeDefinition $code -ReferencedAssemblies "System.Drawing"
[FantasyArtGen]::GenerateAll($ProjectDir)
Write-Host "Generated all 14 hand-inked fantasy sprites!" -ForegroundColor Green
Get-ChildItem -Recurse -File "$ProjectDir\Assets\Sprites\units","$ProjectDir\Assets\Sprites\buildings","$ProjectDir\Assets\Sprites\props" | ForEach-Object {
    $img = [System.Drawing.Image]::FromFile($_.FullName)
    Write-Host ("  - {0} ({1}x{2}, {3:F1} KB)" -f $_.Name, $img.Width, $img.Height, ($_.Length / 1KB))
    $img.Dispose()
}
