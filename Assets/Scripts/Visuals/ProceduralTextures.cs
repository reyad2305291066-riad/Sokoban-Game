using System.Collections.Generic;
using UnityEngine;

namespace IsoBotSokoban
{
    /// <summary>
    /// Generates crisp, stylized procedural textures and 9-slice UI sprites at runtime
    /// so every surface matches the reference illustration with zero external asset dependencies.
    /// </summary>
    public static class ProceduralTextures
    {
        private static Texture2D _stoneFloorTex;
        private static Texture2D _fragileStoneTex;
        private static Texture2D _woodSideTex;
        private static readonly Dictionary<string, Texture2D> _crateTopCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<SwitchColor, Texture2D> _targetPlateCache = new Dictionary<SwitchColor, Texture2D>();
        private static Sprite _roundedPillSprite;
        private static Sprite _circleSprite;
        private static Sprite _starSprite;
        private static Texture2D _softGlowTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            _stoneFloorTex = null;
            _fragileStoneTex = null;
            _woodSideTex = null;
            _crateTopCache.Clear();
            _targetPlateCache.Clear();
            _roundedPillSprite = null;
            _circleSprite = null;
            _starSprite = null;
            _softGlowTex = null;
        }

        public static Texture2D GetStoneFloorTexture()
        {
            if (_stoneFloorTex != null) return _stoneFloorTex;
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            for (int y = 0; y < S; y++)
            {
                float v = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)(S - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));

                    // Subtle organic stone variation
                    float n = Mathf.PerlinNoise(u * 7.3f + 1.4f, v * 7.3f + 3.1f) * 0.65f
                            + Mathf.PerlinNoise(u * 18.0f + 9.2f, v * 18.0f + 4.7f) * 0.35f;
                    Color baseCol = Color.Lerp(IsoPalette.StoneMid, IsoPalette.StoneLight, n);

                    // Outer chamfer groove border
                    if (edge < 0.055f)
                    {
                        float k = edge / 0.055f;
                        baseCol = Color.Lerp(IsoPalette.StoneBevel, baseCol, k * k);
                    }
                    else if (edge < 0.09f)
                    {
                        // Subtle bright inner rim highlight
                        baseCol = Color.Lerp(baseCol, Color.white, 0.08f);
                    }

                    // Carved temple geometric diamond motif (just like the reference stone tiles!)
                    float dx = Mathf.Abs(u - 0.5f);
                    float dy = Mathf.Abs(v - 0.5f);
                    float diamond = dx + dy;
                    float box = Mathf.Max(dx, dy);

                    bool carve = (Mathf.Abs(diamond - 0.28f) < 0.015f)
                              || (Mathf.Abs(diamond - 0.14f) < 0.014f)
                              || (Mathf.Abs(box - 0.33f) < 0.013f && (dx > 0.16f || dy > 0.16f))
                              || (dx < 0.011f && dy > 0.14f && dy < 0.33f)
                              || (dy < 0.011f && dx > 0.14f && dx < 0.33f);

                    if (carve)
                    {
                        baseCol = Color.Lerp(baseCol, IsoPalette.StoneBevel, 0.58f);
                    }

                    px[y * S + x] = baseCol;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            _stoneFloorTex = tex;
            return tex;
        }

        public static Texture2D GetFragileStoneTexture()
        {
            if (_fragileStoneTex != null) return _fragileStoneTex;
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            for (int y = 0; y < S; y++)
            {
                float v = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)(S - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float n = Mathf.PerlinNoise(u * 9f + 5.1f, v * 9f + 2.3f);
                    Color col = Color.Lerp(IsoPalette.FragileStone * 0.9f, IsoPalette.FragileStone * 1.08f, n);

                    if (edge < 0.06f)
                        col = Color.Lerp(IsoPalette.FragileCrack, col, edge / 0.06f);
                    else if (edge < 0.10f)
                        col = Color.Lerp(col, IsoPalette.FragileWarn, 0.35f);

                    // Branching dark fracture cracks radiating from center
                    float cx = u - 0.5f;
                    float cy = v - 0.5f;
                    float wobble1 = (Mathf.PerlinNoise(u * 12f, v * 12f) - 0.5f) * 0.09f;
                    float wobble2 = (Mathf.PerlinNoise(u * 16f + 7f, v * 16f + 3f) - 0.5f) * 0.07f;

                    float crack1 = Mathf.Abs((cx + cy * 0.72f) + wobble1);
                    float crack2 = Mathf.Abs((cx * 0.68f - cy) + wobble2);
                    float crack3 = Mathf.Abs((cy - 0.16f + cx * 0.35f) + wobble1 * 0.8f);

                    float r = Mathf.Sqrt(cx * cx + cy * cy);
                    bool isCrack = (r < 0.44f && (crack1 < 0.017f || crack2 < 0.015f))
                                || (cx > -0.05f && r < 0.38f && crack3 < 0.013f);

                    if (isCrack)
                    {
                        col = IsoPalette.FragileCrack;
                    }
                    else if (r < 0.44f && (crack1 < 0.032f || crack2 < 0.028f))
                    {
                        col = Color.Lerp(col, IsoPalette.FragileWarn, 0.28f);
                    }

                    px[y * S + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            _fragileStoneTex = tex;
            return tex;
        }

        public static Texture2D GetWoodSideTexture(SwitchColor color)
        {
            string key = "side_" + color;
            if (_crateTopCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            Color accentTrim = color == SwitchColor.Green ? IsoPalette.BrassGold : IsoPalette.GetSwitchBaseColor(color);
            Color woodTint = color == SwitchColor.Green ? IsoPalette.WoodBase :
                             Color.Lerp(IsoPalette.WoodBase, IsoPalette.GetSwitchBaseColor(color), 0.26f);

            for (int y = 0; y < S; y++)
            {
                float v = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)(S - 1);
                    float grain = Mathf.PerlinNoise(u * 26f, v * 4.5f) * 0.7f
                                + Mathf.PerlinNoise(u * 8f + 3f, v * 12f) * 0.3f;
                    Color col = Color.Lerp(IsoPalette.WoodDark, Color.Lerp(woodTint, IsoPalette.WoodHighlight, grain), 0.78f);

                    float edgeX = Mathf.Min(u, 1f - u);
                    float edgeY = Mathf.Min(v, 1f - v);
                    bool frame = edgeX < 0.13f || edgeY < 0.13f;

                    if (frame)
                    {
                        float fGrain = Mathf.PerlinNoise(u * 10f + 2f, v * 10f + 5f);
                        col = Color.Lerp(woodTint * 0.92f, IsoPalette.WoodHighlight, fGrain * 0.5f);
                        // Dark inner frame seam
                        if ((edgeX > 0.115f && edgeX < 0.135f) || (edgeY > 0.115f && edgeY < 0.135f))
                            col = IsoPalette.WoodDark;
                    }
                    else
                    {
                        // Vertical wooden planks with crisp grooves
                        float plankPos = (u - 0.13f) / 0.74f * 4f;
                        float plankFrac = plankPos - Mathf.Floor(plankPos);
                        if (plankFrac < 0.055f || plankFrac > 0.945f)
                            col = IsoPalette.WoodDark;

                        // Diagonal brace subtle highlight
                        float diag = Mathf.Abs((u - 0.5f) - (v - 0.5f));
                        if (diag < 0.08f)
                            col = Color.Lerp(col, IsoPalette.WoodHighlight, 0.22f);
                    }

                    // Corner brass / colored metal brackets (matching the reference wooden crates!)
                    bool cornerBracket = (edgeX < 0.16f && edgeY < 0.16f)
                                      || (edgeX < 0.23f && edgeY < 0.075f)
                                      || (edgeY < 0.23f && edgeX < 0.075f);
                    if (cornerBracket)
                    {
                        col = Color.Lerp(accentTrim * 0.85f, accentTrim * 1.15f, (u + v) * 0.5f);
                        // Tiny metallic rivet dots
                        float rx = Mathf.Min(Mathf.Abs(u - 0.08f), Mathf.Abs(u - 0.92f));
                        float ry = Mathf.Min(Mathf.Abs(v - 0.08f), Mathf.Abs(v - 0.92f));
                        if (rx * rx + ry * ry < 0.00055f)
                            col = IsoPalette.BrassDark;
                    }

                    px[y * S + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            _crateTopCache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Top face of crate with bold directional arrow carved & highlighted clearly.
        /// Note: Top quad UVs map +U -> +X (East), +V -> +Z (North), so we draw arrows directly in grid space!
        /// </summary>
        public static Texture2D GetCrateTopTexture(PushRule rule, SwitchColor color)
        {
            string key = $"top_{rule}_{color}";
            if (_crateTopCache.TryGetValue(key, out var cached) && cached != null) return cached;

            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            Color arrowColor = color == SwitchColor.Green ? IsoPalette.BrassGold * 1.12f : IsoPalette.GetSwitchGlowColor(color);
            Color bracketColor = color == SwitchColor.Green ? IsoPalette.BrassGold : IsoPalette.GetSwitchBaseColor(color);
            Color woodTint = color == SwitchColor.Green ? IsoPalette.WoodBase :
                             Color.Lerp(IsoPalette.WoodBase, IsoPalette.GetSwitchBaseColor(color), 0.26f);

            for (int y = 0; y < S; y++)
            {
                float v = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)(S - 1);
                    float grain = Mathf.PerlinNoise(u * 22f, v * 5f);
                    Color col = Color.Lerp(IsoPalette.WoodDark, Color.Lerp(woodTint, IsoPalette.WoodHighlight, grain), 0.78f);

                    float edgeX = Mathf.Min(u, 1f - u);
                    float edgeY = Mathf.Min(v, 1f - v);

                    // Plank grooves inside top panel
                    float plankPos = (u - 0.12f) / 0.76f * 3f;
                    float plankFrac = plankPos - Mathf.Floor(plankPos);
                    if (edgeX > 0.12f && edgeY > 0.12f && (plankFrac < 0.045f || plankFrac > 0.955f))
                        col = IsoPalette.WoodDark;

                    // Outer wood border frame
                    if (edgeX < 0.12f || edgeY < 0.12f)
                    {
                        col = Color.Lerp(woodTint, IsoPalette.WoodHighlight, 0.35f);
                        if ((edgeX > 0.105f && edgeX < 0.125f) || (edgeY > 0.105f && edgeY < 0.125f))
                            col = IsoPalette.WoodDark;
                    }

                    // Corner brackets
                    bool cornerBracket = (edgeX < 0.16f && edgeY < 0.16f)
                                      || (edgeX < 0.22f && edgeY < 0.075f)
                                      || (edgeY < 0.22f && edgeX < 0.075f);
                    if (cornerBracket)
                        col = bracketColor;

                    // Draw crisp directional arrow(s) centered at (0.5, 0.5)
                    float pxC = u - 0.5f;
                    float pyC = v - 0.5f;
                    int arrowHit = EvaluateArrowShape(pxC, pyC, rule);
                    if (arrowHit == 2)
                    {
                        // Inner bright arrow fill
                        col = arrowColor;
                    }
                    else if (arrowHit == 1)
                    {
                        // Crisp dark recessed outline around arrow so it pops at isometric zoom!
                        col = IsoPalette.WoodDark * 0.72f;
                    }

                    px[y * S + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            _crateTopCache[key] = tex;
            return tex;
        }

        // Returns 2 = inside arrow fill, 1 = dark carved outline, 0 = outside
        private static int EvaluateArrowShape(float x, float y, PushRule rule)
        {
            switch (rule)
            {
                case PushRule.OnlyEast:  return EvalSingleArrow(x, y);
                case PushRule.OnlyWest:  return EvalSingleArrow(-x, y);
                case PushRule.OnlyNorth: return EvalSingleArrow(y, -x);
                case PushRule.OnlySouth: return EvalSingleArrow(-y, x);
                case PushRule.AxisEW:    return EvalDoubleArrow(x, y);
                case PushRule.AxisNS:    return EvalDoubleArrow(y, x);
                case PushRule.Omni:      return EvalOmniArrows(x, y);
                default: return 0;
            }
        }

        // Arrow pointing along +X
        private static int EvalSingleArrow(float x, float y)
        {
            float ay = Mathf.Abs(y);
            bool inShaft = x >= -0.27f && x <= 0.05f && ay <= 0.085f;
            bool inHead = x >= 0.02f && x <= 0.30f && ay <= (0.30f - x) * 0.92f;
            if (inShaft || inHead) return 2;

            bool outShaft = x >= -0.305f && x <= 0.06f && ay <= 0.118f;
            bool outHead = x >= -0.01f && x <= 0.34f && ay <= (0.34f - x) * 0.94f;
            return (outShaft || outHead) ? 1 : 0;
        }

        // Bi-directional arrow pointing +X and -X
        private static int EvalDoubleArrow(float x, float y)
        {
            float ax = Mathf.Abs(x);
            float ay = Mathf.Abs(y);
            bool inShaft = ax <= 0.14f && ay <= 0.072f;
            bool inHead = ax >= 0.11f && ax <= 0.32f && ay <= (0.32f - ax) * 0.95f;
            if (inShaft || inHead) return 2;

            bool outShaft = ax <= 0.15f && ay <= 0.105f;
            bool outHead = ax >= 0.08f && ax <= 0.355f && ay <= (0.355f - ax) * 0.97f;
            return (outShaft || outHead) ? 1 : 0;
        }

        // Crisp 4-way omni cross arrows (distinct N/S/E/W arrowheads!)
        private static int EvalOmniArrows(float x, float y)
        {
            float ax = Mathf.Abs(x);
            float ay = Mathf.Abs(y);

            // Inner bright 4-way cross + 4 triangular tips
            bool hShaft = ax <= 0.16f && ay <= 0.048f;
            bool vShaft = ay <= 0.16f && ax <= 0.048f;
            bool hTip = ax >= 0.14f && ax <= 0.31f && ay <= (0.31f - ax) * 0.88f;
            bool vTip = ay >= 0.14f && ay <= 0.31f && ax <= (0.31f - ay) * 0.88f;
            if (hShaft || vShaft || hTip || vTip) return 2;

            bool hShaftOut = ax <= 0.17f && ay <= 0.075f;
            bool vShaftOut = ay <= 0.17f && ax <= 0.075f;
            bool hTipOut = ax >= 0.11f && ax <= 0.345f && ay <= (0.345f - ax) * 0.92f;
            bool vTipOut = ay >= 0.11f && ay <= 0.345f && ax <= (0.345f - ay) * 0.92f;
            return (hShaftOut || vShaftOut || hTipOut || vTipOut) ? 1 : 0;
        }

        /// <summary>
        /// Glowing crosshair target pressure plate texture (matches bottom-right green tile in pic!).
        /// </summary>
        public static Texture2D GetTargetPlateTexture(SwitchColor color)
        {
            if (_targetPlateCache.TryGetValue(color, out var cached) && cached != null) return cached;

            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            Color baseC = IsoPalette.GetSwitchBaseColor(color);
            Color glowC = IsoPalette.GetSwitchGlowColor(color);

            for (int y = 0; y < S; y++)
            {
                float v = y / (float)(S - 1);
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)(S - 1);
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    Color col = Color.Lerp(baseC * 0.85f, glowC, 1f - Mathf.Clamp01(r * 1.4f));

                    // Stone-metallic rim border
                    if (edge < 0.07f)
                    {
                        col = Color.Lerp(IsoPalette.StoneBevel, baseC, edge / 0.07f);
                    }
                    else if (edge < 0.115f)
                    {
                        col = glowC * 1.15f;
                    }

                    // Crisp glowing crosshair reticle in the center (matches reference plate!)
                    bool outerRing = Mathf.Abs(r - 0.24f) < 0.025f;
                    bool centerDot = r < 0.065f;
                    bool tickH = Mathf.Abs(dy) < 0.024f && Mathf.Abs(dx) > 0.15f && Mathf.Abs(dx) < 0.34f;
                    bool tickV = Mathf.Abs(dx) < 0.024f && Mathf.Abs(dy) > 0.15f && Mathf.Abs(dy) < 0.34f;

                    if (outerRing || centerDot || tickH || tickV)
                        col = Color.Lerp(glowC, Color.white, 0.72f);

                    px[y * S + x] = col;
                }
            }

            tex.SetPixels(px);
            tex.Apply(true, false);
            _targetPlateCache[color] = tex;
            return tex;
        }

        public static Texture2D GetSoftGlowTexture()
        {
            if (_softGlowTex != null) return _softGlowTex;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = (x + 0.5f) / S * 2f - 1f;
                    float dy = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = r * r;
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _softGlowTex = tex;
            return tex;
        }

        /// <summary>
        /// Clean 9-sliced rounded pill sprite for all uGUI buttons, badges, and cards.
        /// </summary>
        public static Sprite GetRoundedPillSprite()
        {
            if (_roundedPillSprite != null) return _roundedPillSprite;
            const int S = 64;
            const float R = 16f;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float cx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - S * 0.5f) - (S * 0.5f - R));
                    float cy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - S * 0.5f) - (S * 0.5f - R));
                    float dist = Mathf.Sqrt(cx * cx + cy * cy) - R;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    px[y * S + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            _roundedPillSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(18, 18, 18, 18));
            return _roundedPillSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - S * 0.5f;
                    float dy = y + 0.5f - S * 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - (S * 0.5f - 2f);
                    float a = Mathf.Clamp01(0.5f - dist);
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }

        /// <summary>
        /// Crisp anti-aliased 5-pointed star sprite (avoids missing Unicode star glyphs in TMP default font!).
        /// </summary>
        public static Sprite GetStarSprite()
        {
            if (_starSprite != null) return _starSprite;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[S * S];

            // Precompute 10 alternating outer/inner star polygon vertices
            Vector2[] poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float ang = (90f + i * 36f) * Mathf.Deg2Rad;
                float r = (i % 2 == 0) ? 0.46f : 0.20f;
                poly[i] = new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r);
            }

            for (int y = 0; y < S; y++)
            {
                float py = (y + 0.5f) / S - 0.5f;
                for (int x = 0; x < S; x++)
                {
                    float pxc = (x + 0.5f) / S - 0.5f;
                    // Signed distance approximation to 10-vertex star polygon
                    bool inside = false;
                    float minEdgeDist = 10f;
                    for (int i = 0, j = 9; i < 10; j = i++)
                    {
                        Vector2 a = poly[j];
                        Vector2 b = poly[i];
                        if (((a.y > py) != (b.y > py)) &&
                            (pxc < (b.x - a.x) * (py - a.y) / (b.y - a.y) + a.x))
                            inside = !inside;

                        Vector2 ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(new Vector2(pxc, py) - a, ab) / ab.sqrMagnitude);
                        float d = Vector2.Distance(new Vector2(pxc, py), a + ab * t);
                        if (d < minEdgeDist) minEdgeDist = d;
                    }

                    float signedDist = inside ? minEdgeDist : -minEdgeDist;
                    float alpha = Mathf.Clamp01(signedDist * S * 0.75f + 0.5f);
                    px[y * S + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            _starSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            return _starSprite;
        }
    }
}
