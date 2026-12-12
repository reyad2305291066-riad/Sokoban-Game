using System;
using System.Collections;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Single-source Art Bible palette & easing utilities for IsoBot Sokoban.
    /// Style: Sunlit floating-island diorama puzzle — warm beveled stone & oak wood,
    /// pastel peach-to-sky backdrop, luminous emerald circuits, and crisp slate-navy UI.
    /// </summary>
    public static class IsoPalette
    {
        public static readonly Color SkyTop           = Hex("#ADD9F4");
        public static readonly Color SkyMid           = Hex("#E8F0F4");
        public static readonly Color SkyBottom        = Hex("#FDE0C2");

        public static readonly Color CloudLight       = Hex("#FFFBF4");
        public static readonly Color CloudShadow      = Hex("#EDD8CB");

        public static readonly Color StoneLight       = Hex("#D2C7B6");
        public static readonly Color StoneMid         = Hex("#BFB19D");
        public static readonly Color StoneBevel       = Hex("#968775");
        public static readonly Color StoneSide        = Hex("#A69784");
        public static readonly Color MossStone        = Hex("#596658");
        public static readonly Color MossStoneDark    = Hex("#455046");
        public static readonly Color MossGreen        = Hex("#5A8A43");
        public static readonly Color MossGreenLight   = Hex("#73A852");

        public static readonly Color WoodBase         = Hex("#C77F3A");
        public static readonly Color WoodDark         = Hex("#824819");
        public static readonly Color WoodHighlight    = Hex("#E2A15A");
        public static readonly Color BrassGold        = Hex("#F2BC52");
        public static readonly Color BrassDark        = Hex("#B57E28");

        public static readonly Color RobotPrimary     = Hex("#3AA2EA");
        public static readonly Color RobotSecondary   = Hex("#246EA8");
        public static readonly Color RobotHighlight   = Hex("#6DC6FF");
        public static readonly Color RobotVisor       = Hex("#152940");
        public static readonly Color RobotGlow        = Hex("#B8F8FF");

        public static readonly Color GateSteel        = Hex("#73818F");
        public static readonly Color GateFrame        = Hex("#4A5663");
        public static readonly Color PortalStone      = Hex("#7F8D97");

        public static readonly Color CircuitIdle      = Hex("#36E082");
        public static readonly Color CircuitActive    = Hex("#6DFFB0");
        public static readonly Color TileSelectGlow   = Hex("#9CFFBA");

        public static readonly Color SwitchRed        = Hex("#E64F5B");
        public static readonly Color SwitchRedGlow    = Hex("#FF8A94");
        public static readonly Color SwitchBlue       = Hex("#3C92F5");
        public static readonly Color SwitchBlueGlow   = Hex("#89C8FF");

        public static readonly Color FragileStone     = Hex("#C9A57C");
        public static readonly Color FragileCrack     = Hex("#5B412D");
        public static readonly Color FragileWarn      = Hex("#E88C43");

        public static readonly Color SunKeyLight      = Hex("#FFF2D8");
        public static readonly Color AmbientSky       = Hex("#A9D1F2");
        public static readonly Color AmbientEquator   = Hex("#E3D8CC");
        public static readonly Color AmbientGround    = Hex("#8F7866");

        public static readonly Color UiDarkSlate      = Hex("#3B4E64");
        public static readonly Color UiDarkSlateDeep  = Hex("#293849");
        public static readonly Color UiDarkSlateHover = Hex("#4E6580");
        public static readonly Color UiScrim          = new Color(0.14f, 0.20f, 0.28f, 0.72f);
        public static readonly Color UiInkDark        = Hex("#233345");
        public static readonly Color UiTextLight      = Hex("#F5F9FD");
        public static readonly Color UiTextMuted      = Hex("#C2D2E2");
        public static readonly Color UiWarnAmber      = Hex("#C95E0E");
        public static readonly Color UiDangerRed      = Hex("#C92A37");

        public static Color Hex(string html)
        {
            ColorUtility.TryParseHtmlString(html, out var c);
            return c;
        }

        public static Color GetSwitchBaseColor(SwitchColor color)
        {
            switch (color)
            {
                case SwitchColor.Red: return SwitchRed;
                case SwitchColor.Blue: return SwitchBlue;
                default: return CircuitIdle;
            }
        }

        public static Color GetSwitchGlowColor(SwitchColor color)
        {
            switch (color)
            {
                case SwitchColor.Red: return SwitchRedGlow;
                case SwitchColor.Blue: return SwitchBlueGlow;
                default: return CircuitActive;
            }
        }
    }

    /// <summary>
    /// Zero-dependency easing curves and coroutine tween helper.
    /// Runs on unscaled time by default so UI/shell animations stay fluid while paused.
    /// </summary>
    public static class Ease
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float f = 1f - t;
            return 1f - f * f * f;
        }

        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float f = t - 1f;
            return 1f + c3 * f * f * f + c1 * f * f;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f || t >= 1f) return t;
            const float c4 = (2f * Mathf.PI) / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            if (duration <= 0.0001f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                apply?.Invoke(ease != null ? ease(u) : u);
                yield return null;
            }

            apply?.Invoke(1f);
        }
    }
}
