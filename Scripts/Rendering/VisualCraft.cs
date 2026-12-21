using System;
using Godot;

namespace ForsakenLords.Rendering
{
    /// <summary>
    /// Shared volumetric visual craft suite (ported from Immune Vector / Wyrm-Morph):
    /// silky Gaussian radial glows, volumetric aura rings, and feathered drop-shadows.
    /// 100% Forward+ & GLES3/WebGL2 safe.
    /// </summary>
    public static class VisualCraft
    {
        private static ImageTexture? _softGlowTex;
        private static ImageTexture? _softRingGlowTex;
        private static ImageTexture? _softShadowTex;

        public static ImageTexture SoftGlowTex { get { EnsureTextures(); return _softGlowTex!; } }
        public static ImageTexture SoftRingGlowTex { get { EnsureTextures(); return _softRingGlowTex!; } }
        public static ImageTexture SoftShadowTex { get { EnsureTextures(); return _softShadowTex!; } }

        public static void EnsureTextures()
        {
            if (_softGlowTex != null) return;

            {
                const int sz = 128;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float fall = Math.Clamp(1f - d, 0f, 1f);
                        float a = fall * fall * (0.45f + 0.55f * fall) * MathF.Exp(-d * d * 1.45f);
                        data[idx++] = 255; data[idx++] = 255; data[idx++] = 255;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softGlowTex = ImageTexture.CreateFromImage(img);
            }

            {
                const int sz = 128;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float ring = MathF.Exp(-MathF.Pow((d - 0.74f) / 0.14f, 2f));
                        float edgeFade = Math.Clamp((1f - d) * 4.5f, 0f, 1f);
                        data[idx++] = 255; data[idx++] = 255; data[idx++] = 255;
                        data[idx++] = (byte)Math.Clamp((int)(ring * edgeFade * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softRingGlowTex = ImageTexture.CreateFromImage(img);
            }

            {
                const int sz = 96;
                byte[] data = new byte[sz * sz * 4];
                int idx = 0;
                float inv = 1f / (sz * 0.5f);
                for (int y = 0; y < sz; y++)
                {
                    float dy = (y + 0.5f - sz * 0.5f) * inv;
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x + 0.5f - sz * 0.5f) * inv;
                        float d = MathF.Sqrt(dx * dx + dy * dy);
                        float t = Math.Clamp(1f - d, 0f, 1f);
                        float a = t * t * (3f - 2f * t);
                        data[idx++] = 6; data[idx++] = 8; data[idx++] = 14;
                        data[idx++] = (byte)Math.Clamp((int)(a * 255f), 0, 255);
                    }
                }
                using var img = Image.CreateFromData(sz, sz, false, Image.Format.Rgba8, data);
                _softShadowTex = ImageTexture.CreateFromImage(img);
            }
        }

        public static void DrawSoftGlow(CanvasItem ci, Vector2 center, float radius, Color color) =>
            ci.DrawTextureRect(SoftGlowTex, new Rect2(center - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)), false, color);

        public static void DrawSoftRing(CanvasItem ci, Vector2 center, float radius, Color color) =>
            ci.DrawTextureRect(SoftRingGlowTex, new Rect2(center - new Vector2(radius, radius), new Vector2(radius * 2f, radius * 2f)), false, color);

        public static void DrawDropShadow(CanvasItem ci, Vector2 center, float radiusX, float radiusY, float alpha = 0.50f) =>
            ci.DrawTextureRect(SoftShadowTex, new Rect2(center - new Vector2(radiusX, radiusY), new Vector2(radiusX * 2f, radiusY * 2f)), false, new Color(1f, 1f, 1f, alpha));
    }
}
