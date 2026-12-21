using System;
using Godot;

namespace ForsakenLords.UI
{
    /// <summary>
    /// Wonky Wolf Games signature animated opening splash:
    /// Starry winter night, Wonky Wolf howling at a snowman until its carrot nose pops off and bounces into the snow!
    /// Cleanly skippable via any key, click, gamepad button, or screen tap.
    /// </summary>
    public partial class StudioSplashOverlay : Control
    {
        public const float TotalDuration = 5.65f;

        public bool IsPlaying { get; private set; }
        public event Action? OnHowlCue;
        public event Action? OnNosePlopCue;
        public event Action? OnFinished;

        private float _time;
        private bool _howlFired;
        private bool _plopFired;

        private Texture2D? _wolfNormal;
        private Texture2D? _wolfHowl;
        private Texture2D? _snowHappy;
        private Texture2D? _snowShocked;
        private Font? _fontBold;
        private Font? _fontSemi;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Stop;
            Visible = false;

            _wolfNormal = GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_logo.png");
            _wolfHowl = GD.Load<Texture2D>("res://Assets/Sprites/ui/wonky_wolf_howl.png");
            _snowHappy = GD.Load<Texture2D>("res://Assets/Sprites/ui/snowman_happy.png");
            _snowShocked = GD.Load<Texture2D>("res://Assets/Sprites/ui/snowman_shocked.png");
            _fontBold = GD.Load<Font>("res://Assets/Fonts/Rajdhani-Bold.ttf") ?? ThemeDB.FallbackFont;
            _fontSemi = GD.Load<Font>("res://Assets/Fonts/Rajdhani-SemiBold.ttf") ?? ThemeDB.FallbackFont;
        }

        public void StartSplash()
        {
            _time = 0f;
            _howlFired = false;
            _plopFired = false;
            IsPlaying = true;
            Visible = true;
            QueueRedraw();
        }

        public void Skip()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            Visible = false;
            OnFinished?.Invoke();
        }

        public override void _Input(InputEvent @event)
        {
            if (!IsPlaying || _time < 0.35f) return;

            bool dismiss = (@event is InputEventKey k && k.Pressed && !k.Echo)
                || (@event is InputEventMouseButton mb && mb.Pressed)
                || (@event is InputEventScreenTouch st && st.Pressed)
                || (@event is InputEventJoypadButton jb && jb.Pressed);

            if (dismiss)
            {
                GetViewport().SetInputAsHandled();
                Skip();
            }
        }

        public override void _Process(double delta)
        {
            if (!IsPlaying) return;

            _time += (float)delta;
            if (!_howlFired && _time >= 1.60f)
            {
                _howlFired = true;
                OnHowlCue?.Invoke();
            }
            if (!_plopFired && _time >= 2.34f)
            {
                _plopFired = true;
                OnNosePlopCue?.Invoke();
            }

            if (_time >= TotalDuration)
            {
                Skip();
                return;
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            if (!IsPlaying) return;

            float w = Size.X;
            float h = Size.Y;
            if (w <= 1f || h <= 1f) return;

            bool mob = h > w * 1.05f;
            float t = _time;
            float fadeIn = Mathf.Clamp(t / 0.35f, 0f, 1f);
            float fadeOut = Mathf.Clamp((TotalDuration - t) / 0.55f, 0f, 1f);
            float alpha = fadeIn * fadeOut;

            bool howling = t >= 1.60f && t < 3.05f;
            float howlEnv = howling ? Mathf.Sin(Mathf.Clamp((t - 1.60f) / 1.45f, 0f, 1f) * Mathf.Pi) : 0f;
            Vector2 camShake = howling
                ? new Vector2(Mathf.Sin(t * 58f) * 3.5f * howlEnv, Mathf.Cos(t * 47f) * 2.5f * howlEnv)
                : Vector2.Zero;

            // Deep starry winter night sky
            DrawRect(new Rect2(0, 0, w, h), new Color(0.02f, 0.04f, 0.10f, 1f), true);
            DrawCircle(new Vector2(w * 0.5f, h * 0.42f), Mathf.Min(w, h) * 0.52f, new Color(0.08f, 0.24f, 0.42f, 0.24f * alpha));

            // Twinkling stars
            for (int i = 0; i < 42; i++)
            {
                float sx = Mathf.PosMod(i * 197.3f + 41f, w);
                float sy = Mathf.PosMod(i * 89.7f + 19f, h * 0.56f);
                float tw = 0.45f + 0.55f * Mathf.Sin(t * 3.4f + i * 2.1f);
                DrawCircle(new Vector2(sx, sy), 1.2f + (i % 3) * 0.7f, new Color(0.86f, 0.95f, 1.0f, 0.72f * tw * alpha));
            }

            // Moon glow
            Vector2 moonPos = new Vector2(w * 0.5f, h * (mob ? 0.24f : 0.22f)) + camShake * 0.2f;
            DrawCircle(moonPos, mob ? 68f : 78f, new Color(0.45f, 0.86f, 1.0f, 0.12f * alpha));
            DrawCircle(moonPos, mob ? 38f : 44f, new Color(0.92f, 0.97f, 1.0f, 0.90f * alpha));

            float groundY = h * (mob ? 0.56f : 0.58f);
            float hillW = Mathf.Min(w * 0.90f, mob ? 560f : 740f);

            // Pine tree silhouettes behind snowy hill
            float[] treeOffsets = { -0.40f, -0.26f, -0.06f, 0.11f, 0.29f, 0.41f };
            float[] treeHeights = { 54f, 68f, 48f, 62f, 70f, 52f };
            Color treeCol = new Color(0.06f, 0.14f, 0.24f, 0.85f * alpha);
            for (int tr = 0; tr < treeOffsets.Length; tr++)
            {
                float tx = w * 0.5f + hillW * treeOffsets[tr] + camShake.X * 0.35f;
                float th = treeHeights[tr];
                float ty = groundY - 4f + camShake.Y * 0.35f;
                for (int tier = 0; tier < 3; tier++)
                {
                    float wTier = (22f - tier * 5f) * (th / 56f);
                    float baseY = ty - tier * (th * 0.27f);
                    float tipY = baseY - th * 0.44f;
                    DrawColoredPolygon(new[] { new Vector2(tx - wTier, baseY), new Vector2(tx, tipY), new Vector2(tx + wTier, baseY) }, treeCol);
                }
            }

            // Snowy hill
            var hillPts = new Vector2[25];
            for (int i = 0; i <= 24; i++)
            {
                float f = i / 24f;
                float hx = (w - hillW) * 0.5f + f * hillW + camShake.X * 0.6f;
                float arch = Mathf.Sin(f * Mathf.Pi);
                float hy = groundY + 26f - arch * 34f + camShake.Y * 0.6f;
                hillPts[i] = new Vector2(hx, hy);
            }
            DrawColoredPolygon(hillPts, new Color(0.84f, 0.93f, 1.0f, 0.96f * alpha));
            DrawPolyline(hillPts, new Color(1.0f, 1.0f, 1.0f, 0.94f * alpha), 2.8f, true);

            float spread = Mathf.Min(hillW * 0.28f, mob ? 140f : 196f);
            float charSize = mob ? 180f : 220f;
            Vector2 wolfPos = new Vector2(w * 0.5f - spread, groundY - charSize * 0.35f) + camShake;
            Vector2 snowPos = new Vector2(w * 0.5f + spread, groundY - charSize * 0.37f) + camShake;

            // Ground shadows
            DrawCircle(new Vector2(wolfPos.X, groundY + 6f), charSize * 0.24f, new Color(0.08f, 0.16f, 0.34f, 0.25f * alpha));
            DrawCircle(new Vector2(snowPos.X, groundY + 6f), charSize * 0.22f, new Color(0.08f, 0.16f, 0.34f, 0.25f * alpha));

            // 1. Wonky Wolf mascot animation
            float pop = Mathf.Clamp(t / 0.48f, 0f, 1f);
            float popScale = Mathf.Lerp(0.25f, 1.0f, 1f - Mathf.Pow(1f - pop, 3f) * Mathf.Cos(pop * Mathf.Pi * 1.9f));
            bool inhaling = t >= 1.10f && t < 1.60f;
            bool proud = t >= 3.05f;

            float sxWolf = popScale;
            float syWolf = popScale;
            float tiltWolf;
            float liftWolf = 0f;

            if (inhaling)
            {
                float ip = (t - 1.10f) / 0.50f;
                float ease = ip * ip * (3f - 2f * ip);
                sxWolf *= 1f + 0.14f * ease;
                syWolf *= 1f - 0.10f * ease;
                tiltWolf = Mathf.DegToRad(-7f * ease);
                liftWolf = 8f * ease;
            }
            else if (howling)
            {
                float hp = Mathf.Clamp((t - 1.60f) / 0.16f, 0f, 1f);
                float tremor = Mathf.Sin(t * 52f) * 3.0f * howlEnv;
                sxWolf *= 1f - 0.04f * howlEnv;
                syWolf *= 1f + 0.10f * howlEnv;
                tiltWolf = Mathf.DegToRad(-12f * hp + tremor);
                liftWolf = -11f * howlEnv;
            }
            else if (proud)
            {
                float pt = t - 3.05f;
                tiltWolf = Mathf.DegToRad(12f) * Mathf.Sin(pt * 7.8f) * Mathf.Exp(-pt * 1.6f)
                         + Mathf.DegToRad(3.5f) * Mathf.Sin(pt * 2.5f);
                liftWolf = -Mathf.Abs(Mathf.Sin(pt * 5.2f)) * 7f * Mathf.Exp(-pt * 1.8f);
            }
            else
            {
                tiltWolf = Mathf.DegToRad(4f) * Mathf.Sin(t * 3.6f);
                liftWolf = Mathf.Sin(t * 4.2f) * 3.5f;
            }

            float aura = inhaling ? 0.14f : (howling ? 0.26f * howlEnv : 0.08f);
            DrawCircle(wolfPos + new Vector2(0f, liftWolf), charSize * (0.58f + aura * 0.4f), new Color(0.28f, 0.86f, 1.0f, (0.18f + aura) * alpha));

            Texture2D? wolfTex = howling && _wolfHowl != null ? _wolfHowl : _wolfNormal;
            if (wolfTex != null)
            {
                DrawSetTransform(wolfPos + new Vector2(0f, liftWolf), tiltWolf, new Vector2(sxWolf, syWolf));
                DrawTextureRect(wolfTex, new Rect2(-charSize * 0.5f, -charSize * 0.5f, charSize, charSize), false, new Color(1.05f, 1.05f, 1.08f, alpha));
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            }

            // Crown sparkles on proud reveal
            if (proud)
            {
                float spkA = Mathf.Clamp((t - 3.10f) / 0.30f, 0f, 1f) * fadeOut;
                for (int k = 0; k < 4; k++)
                {
                    float ang = -Mathf.Pi * 0.78f + k * 0.54f + Mathf.Sin(t * 2.5f + k) * 0.10f;
                    Vector2 sp = wolfPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (charSize * 0.52f);
                    float tw = 0.55f + 0.45f * Mathf.Sin(t * 9.0f + k * 1.9f);
                    float sz = 10f * tw;
                    Color sc = (k % 2 == 0)
                        ? new Color(1.0f, 0.90f, 0.45f, 0.92f * spkA * tw)
                        : new Color(0.45f, 0.96f, 1.0f, 0.92f * spkA * tw);
                    DrawLine(sp + new Vector2(-sz, 0), sp + new Vector2(sz, 0), sc, 2.2f, true);
                    DrawLine(sp + new Vector2(0, -sz), sp + new Vector2(0, sz), sc, 2.2f, true);
                }
            }

            // 2. Sonic howl rings & "AWOOOO!!"
            if (t >= 1.62f && t <= 3.12f)
            {
                Vector2 mouth = wolfPos + new Vector2(charSize * 0.34f, -charSize * 0.14f);
                Vector2 target = snowPos + new Vector2(-24f, -30f);
                for (int r = 0; r < 6; r++)
                {
                    float wt = (t - 1.62f) - r * 0.16f;
                    if (wt < 0f || wt > 0.74f) continue;
                    float u = wt / 0.74f;
                    Vector2 wp = mouth.Lerp(target, u) + new Vector2(0f, Mathf.Sin(u * Mathf.Pi) * -16f);
                    float wr = Mathf.Lerp(16f, 58f, u);
                    float wa = (1f - u) * Mathf.Min(1f, u * 5.5f) * alpha;
                    Color col = (r % 2 == 0)
                        ? new Color(0.45f, 0.96f, 1.0f, 0.94f * wa)
                        : new Color(1.0f, 0.88f, 0.42f, 0.92f * wa);
                    DrawArc(wp, wr, -0.78f, 0.78f, 20, col, 4.0f - u * 1.5f, true);
                }

                float txtU = Mathf.Clamp((t - 1.70f) / 1.25f, 0f, 1f);
                float txtA = Mathf.Sin(txtU * Mathf.Pi) * alpha;
                if (txtA > 0.02f)
                {
                    Vector2 howlPos = mouth.Lerp(target, 0.48f) + new Vector2(0f, -66f - txtU * 20f + Mathf.Sin(t * 14f) * 4f);
                    DrawCentered(_fontBold!, howlPos, "AWOOOO!!", mob ? 30 : 34, new Color(1.0f, 0.92f, 0.46f, txtA));
                }
            }

            // 3. Snowman & popping carrot nose
            bool noseDetached = t >= 2.34f;
            float rattle = (t >= 1.88f && t < 2.92f) ? Mathf.Sin(t * 64f) * (7.0f * (1f - (t - 1.88f) / 1.04f)) : 0f;
            float snowPop = Mathf.Clamp((t - 0.12f) / 0.44f, 0f, 1f);
            float snowScale = Mathf.Lerp(0.28f, 1.0f, 1f - Mathf.Pow(1f - snowPop, 3f) * Mathf.Cos(snowPop * Mathf.Pi * 1.6f));

            float snowLean = 0f;
            float snowJump = 0f;
            if (t >= 1.88f && t < 2.34f)
                snowLean = Mathf.DegToRad(9f * ((t - 1.88f) / 0.46f));
            else if (noseDetached)
            {
                float st = t - 2.34f;
                snowJump = -Mathf.Sin(Mathf.Clamp(st / 0.34f, 0f, 1f) * Mathf.Pi) * 18f;
                snowLean = Mathf.DegToRad(8f * Mathf.Exp(-st * 2.2f) + 2f * Mathf.Sin(st * 2.8f));
            }
            else
                snowLean = Mathf.DegToRad(2.5f * Mathf.Sin(t * 3.1f + 1.2f));

            Vector2 snowCenter = snowPos + new Vector2(rattle, snowJump);
            Texture2D? snowTex = noseDetached && _snowShocked != null ? _snowShocked : _snowHappy;
            if (snowTex != null)
            {
                DrawSetTransform(snowCenter, snowLean, new Vector2(snowScale, snowScale));
                DrawTextureRect(snowTex, new Rect2(-charSize * 0.5f, -charSize * 0.5f, charSize, charSize), false, new Color(1.04f, 1.05f, 1.08f, alpha));
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            }

            // Carrot nose flight & double bounce
            Vector2 noseAttach = snowCenter + new Vector2(-charSize * 0.035f, -charSize * 0.125f);
            Vector2 nosePos = noseAttach;
            float noseRot = snowLean;
            float noseScale = snowScale * (mob ? 0.88f : 1.0f);

            if (noseDetached)
            {
                float nt = t - 2.34f;
                float landY = groundY + 1f;
                float b1X = snowPos.X - spread * 0.46f;
                float b2X = snowPos.X - spread * 0.72f;
                float finalX = snowPos.X - spread * 0.84f;

                if (nt < 0.58f)
                {
                    float u = nt / 0.58f;
                    nosePos = new Vector2(Mathf.Lerp(noseAttach.X, b1X, u), noseAttach.Y - 40f * u + (landY - noseAttach.Y + 40f) * u * u);
                    noseRot = -nt * 13.5f;
                }
                else if (nt < 0.96f)
                {
                    float bu = (nt - 0.58f) / 0.38f;
                    nosePos = new Vector2(Mathf.Lerp(b1X, b2X, bu), landY - Mathf.Sin(bu * Mathf.Pi) * 40f);
                    noseRot = -0.58f * 13.5f - bu * 5.2f;
                }
                else if (nt < 1.22f)
                {
                    float bu2 = (nt - 0.96f) / 0.26f;
                    nosePos = new Vector2(Mathf.Lerp(b2X, finalX, bu2), landY - Mathf.Sin(bu2 * Mathf.Pi) * 16f);
                    noseRot = -0.58f * 13.5f - 5.2f - bu2 * 2.4f;
                }
                else
                {
                    nosePos = new Vector2(finalX, landY - 2f);
                    noseRot = Mathf.DegToRad(-124f);
                }

                if (nt >= 0.56f && nt < 1.25f)
                {
                    float pu = (nt - 0.56f) / 0.69f;
                    DrawCentered(_fontSemi!, new Vector2(b1X, landY - 24f - pu * 22f), "*boing!*", 18, new Color(0.55f, 0.95f, 1.0f, (1f - pu) * alpha));
                }
                if (nt >= 0.95f && nt < 1.75f)
                {
                    float pu2 = (nt - 0.95f) / 0.80f;
                    DrawCentered(_fontSemi!, new Vector2(b2X, landY - 20f - pu2 * 20f), "*plop!*", 18, new Color(1.0f, 0.72f, 0.34f, (1f - pu2) * alpha));
                }
            }
            else if (t >= 1.88f)
            {
                noseRot = snowLean + Mathf.DegToRad(Mathf.Sin(t * 58f) * 22f);
            }

            DrawSetTransform(nosePos, noseRot, new Vector2(noseScale, noseScale));
            var carrot = new[] { new Vector2(2f, -6.5f), new Vector2(-34f, 1.0f), new Vector2(2f, 6.5f) };
            DrawColoredPolygon(carrot, new Color(1.0f, 0.48f, 0.10f, alpha));
            DrawPolyline(new[] { carrot[0], carrot[1], carrot[2], carrot[0] }, new Color(0.14f, 0.12f, 0.20f, 0.95f * alpha), 2.2f, true);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

            // Drifting snowflakes
            float wind = howling ? 210f * howlEnv : 18f;
            for (int i = 0; i < 32; i++)
            {
                float sx = Mathf.PosMod(i * 163.7f + t * (16f + (i % 5) * 6f) + (howling ? (t - 1.60f) * wind * 0.7f : 0f), w);
                float sy = Mathf.PosMod(i * 91.3f + t * (32f + (i % 5) * 12f), groundY + 42f);
                DrawCircle(new Vector2(sx, sy), 1.6f + (i % 3) * 1.1f, new Color(0.90f, 0.97f, 1.0f, 0.62f * alpha));
            }

            // 4. Studio Title Reveal
            float textIn = Mathf.Clamp((t - 3.05f) / 0.45f, 0f, 1f);
            float textEase = 1f - Mathf.Pow(1f - textIn, 3f);
            float textAlpha = textEase * fadeOut;
            if (textAlpha > 0.01f)
            {
                float titleY = groundY + (mob ? 92f : 86f) + (1f - textEase) * 20f;
                DrawCentered(_fontBold!, new Vector2(w * 0.5f, titleY), "WONKY WOLF GAMES", mob ? 38 : 46, new Color(1.0f, 0.89f, 0.48f, textAlpha));

                float ruleW = (mob ? 240f : 310f) * textEase;
                float ruleY = titleY + 28f;
                DrawLine(new Vector2(w * 0.5f - ruleW * 0.5f, ruleY), new Vector2(w * 0.5f + ruleW * 0.5f, ruleY),
                    new Color(0.45f, 0.92f, 1.0f, 0.78f * textAlpha), 2.4f, true);

                DrawCentered(_fontSemi!, new Vector2(w * 0.5f, ruleY + 26f), "P R E S E N T S", mob ? 17 : 19, new Color(0.78f, 0.94f, 1.0f, 0.95f * textAlpha));
            }

            float skipAlpha = Mathf.Clamp((t - 0.65f) / 0.35f, 0f, 1f) * fadeOut * 0.55f;
            if (skipAlpha > 0.01f)
            {
                DrawCentered(_fontSemi!, new Vector2(w * 0.5f, h - 26f), "PRESS ANY KEY, BUTTON, OR TAP TO SKIP", 13, new Color(0.75f, 0.82f, 0.92f, skipAlpha));
            }
        }

        private void DrawCentered(Font font, Vector2 center, string text, int size, Color color)
        {
            Vector2 sz = font.GetStringSize(text, HorizontalAlignment.Center, -1, size);
            Vector2 pos = center + new Vector2(-sz.X * 0.5f, sz.Y * 0.32f);
            DrawString(font, pos + new Vector2(2f, 2f), text, HorizontalAlignment.Left, -1, size, new Color(0f, 0f, 0f, color.A * 0.75f));
            DrawString(font, pos, text, HorizontalAlignment.Left, -1, size, color);
        }
    }
}

