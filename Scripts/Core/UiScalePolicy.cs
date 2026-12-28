using System;

namespace ForsakenLords.Core
{
    public enum UiLayoutTier
    {
        Desktop = 0,
        Tablet = 1,
        Phone = 2
    }

    public readonly struct UiLayoutDecision
    {
        public UiLayoutTier Tier { get; }
        public float ContentScale { get; }
        public float LogicalWidth { get; }
        public float LogicalHeight { get; }
        public int MinTouchHeight { get; }
        public int ModalPadH { get; }
        public int ModalPadV { get; }
        public bool IsPortrait { get; }
        public bool IsCompactHud { get; }
        public bool IsScaleClamped { get; }

        public UiLayoutDecision(
            UiLayoutTier tier,
            float contentScale,
            float logicalWidth,
            float logicalHeight,
            int minTouchHeight,
            int modalPadH,
            int modalPadV,
            bool isPortrait,
            bool isCompactHud,
            bool isScaleClamped = false)
        {
            Tier = tier;
            ContentScale = contentScale;
            LogicalWidth = logicalWidth;
            LogicalHeight = logicalHeight;
            MinTouchHeight = minTouchHeight;
            ModalPadH = modalPadH;
            ModalPadV = modalPadV;
            IsPortrait = isPortrait;
            IsCompactHud = isCompactHud;
            IsScaleClamped = isScaleClamped;
        }
    }

    /// <summary>
    /// Pure C# screen-size and device-tier scaling policy shared across Desktop, Android, iOS, and WebAssembly.
    /// Computes a safe ContentScaleFactor so menus, buttons, and sliders remain physically readable and touch-friendly
    /// on small phones while preserving crisp 1.0x framing on desktop displays.
    /// </summary>
    public static class UiScalePolicy
    {
        public const float BaseViewportWidth = 1280f;
        public const float BaseViewportHeight = 720f;
        public const int MinScalePct = 85;
        public const int MaxScalePct = 150;
        public const float MinLogicalWidth = 420f;
        public const float MinLogicalHeight = 320f;

        public static int SnapScalePct(int raw)
        {
            int clamped = Math.Clamp(raw, MinScalePct, MaxScalePct);
            int snapped = ((clamped + 2) / 5) * 5;
            return Math.Clamp(snapped, MinScalePct, MaxScalePct);
        }

        public static UiLayoutTier DetectTier(
            float widthPx,
            float heightPx,
            float screenDpi,
            bool isMobileOs,
            bool isWebTouch)
        {
            float w = MathF.Max(1f, widthPx);
            float h = MathF.Max(1f, heightPx);
            float shortSide = MathF.Min(w, h);
            float longSide = MathF.Max(w, h);

            if (isMobileOs)
            {
                if (screenDpi >= 120f)
                {
                    float diagInches = MathF.Sqrt(w * w + h * h) / screenDpi;
                    if (diagInches > 1.5f && diagInches < 7.2f) return UiLayoutTier.Phone;
                    if (diagInches >= 7.2f && diagInches < 11.5f) return UiLayoutTier.Tablet;
                }
                return shortSide < 1200f ? UiLayoutTier.Phone : UiLayoutTier.Tablet;
            }

            if (isWebTouch)
            {
                // Web passes CSS pixels (e.g. 844x390 phone, 1024x768 tablet).
                if (shortSide < 540f || longSide < 960f) return UiLayoutTier.Phone;
                if (shortSide < 920f) return UiLayoutTier.Tablet;
                return UiLayoutTier.Desktop;
            }

            // Desktop / non-touch window size fallback.
            if (w < 960f || h < 560f) return UiLayoutTier.Phone;
            if (w < 1180f || h < 660f) return UiLayoutTier.Tablet;
            return UiLayoutTier.Desktop;
        }

        public static UiLayoutDecision Compute(
            float windowWidthPx,
            float windowHeightPx,
            float screenDpi,
            bool isMobileOs,
            bool isWebTouch,
            int userScalePct,
            int layoutOverride = 0)
        {
            float winW = MathF.Max(320f, windowWidthPx);
            float winH = MathF.Max(240f, windowHeightPx);
            bool isPortrait = winH > winW * 1.05f;

            // Base logical viewport under stretch/mode="canvas_items" + stretch/aspect="expand"
            float baseFitScale = MathF.Min(winW / BaseViewportWidth, winH / BaseViewportHeight);
            if (baseFitScale < 0.01f) baseFitScale = 1f;
            float baseLogicalW = winW / baseFitScale;
            float baseLogicalH = winH / baseFitScale;

            UiLayoutTier tier = DetectTier(winW, winH, screenDpi, isMobileOs, isWebTouch);
            if (layoutOverride == 1) tier = UiLayoutTier.Phone;
            else if (layoutOverride == 2) tier = UiLayoutTier.Desktop;

            float autoScale = 1.0f;
            if (isMobileOs || isWebTouch)
            {
                if (tier == UiLayoutTier.Phone)
                {
                    if (isPortrait)
                    {
                        // Portrait phones have baseLogicalW=1280 and huge height; boost aggressively
                        // so buttons and modals feel native-sized instead of miniature.
                        autoScale = Math.Clamp(baseLogicalW / 500f, 1.55f, 2.20f);
                    }
                    else
                    {
                        // Landscape phones (often 20:9 => 1600x720 baseLogical): boost so logical
                        // height lands ~425px and physical buttons are large and comfortably tappable.
                        autoScale = Math.Clamp(baseLogicalH / 425f, 1.40f, 1.72f);
                    }
                }
                else if (tier == UiLayoutTier.Tablet)
                {
                    autoScale = isPortrait
                        ? Math.Clamp(baseLogicalW / 820f, 1.22f, 1.48f)
                        : Math.Clamp(baseLogicalH / 560f, 1.18f, 1.38f);
                }
            }
            else if (tier == UiLayoutTier.Phone && layoutOverride == 1)
            {
                // Explicit desktop preview of Compact/Phone mode: gentle boost only when window fits cleanly.
                autoScale = winW >= 960f && winH >= 540f ? 1.15f : 1.0f;
            }

            float userFactor = SnapScalePct(userScalePct) / 100f;
            float desiredScale = autoScale * userFactor;

            // Safety bounds so neither axis collapses below minimum playable UI dimensions.
            float maxScaleW = baseLogicalW / MinLogicalWidth;
            float maxScaleH = baseLogicalH / MinLogicalHeight;
            float safeMaxScale = MathF.Max(0.85f, MathF.Min(2.35f, MathF.Min(maxScaleW, maxScaleH)));
            float finalScale = Math.Clamp(desiredScale, 0.85f, safeMaxScale);
            bool isScaleClamped = desiredScale > safeMaxScale + 0.015f;

            float effW = baseLogicalW / finalScale;
            float effH = baseLogicalH / finalScale;

            int minTouchH = tier == UiLayoutTier.Phone ? 50 : (tier == UiLayoutTier.Tablet ? 46 : 42);
            int padH = tier == UiLayoutTier.Phone ? 14 : (tier == UiLayoutTier.Tablet ? 18 : 24);
            int padV = tier == UiLayoutTier.Phone ? 12 : (tier == UiLayoutTier.Tablet ? 16 : 20);
            bool compactHud = tier == UiLayoutTier.Phone || effW < 1040f || layoutOverride == 1;

            return new UiLayoutDecision(
                tier,
                finalScale,
                effW,
                effH,
                minTouchH,
                padH,
                padV,
                isPortrait,
                compactHud,
                isScaleClamped);
        }
    }
}
