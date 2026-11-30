using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// A physical-looking UI block, no outline. Back to front: soft tinted drop shadow → lip (the 3D bottom face, deep
    /// hue-shifted tone) → face (hue-shifted vertical gradient + crisp light top rim from the bevel sprite) → soft
    /// highlight band over the upper part. Pressing sinks the face onto the lip.
    /// </summary>
    [System.Serializable]
    public struct Block
    {
        public RectTransform root;   // layout rect (face size)
        public RectTransform face;   // moves down when pressed
        public Image faceImage, lipImage, edgeImage, shadowImage, glossImage;

        public void SetColors(Color faceColor, Color lipColor)
        {
            faceImage.color = UiKit.BevelTint(faceColor);
            lipImage.color = lipColor;
            if (edgeImage) edgeImage.color = UiKit.Ink(lipColor);
        }
    }

    /// <summary>Two-layer title text: a dark extruded back layer + a gradient face with inner dark / outer light strokes.</summary>
    [System.Serializable]
    public struct TitleText
    {
        public RectTransform root;
        public TextMeshProUGUI face, back;

        public string Text
        {
            set
            {
                face.text = value;
                back.text = value;
            }
        }

        public void SetGradient(Color top, Color bottom) => UiKit.Gradient(face, top, bottom);
    }

    /// <summary>
    /// Shared styling: text materials, colour ramps and the few things still made in code (flying coins, the button
    /// shine). Screens are prefabs; their colours come from <see cref="UiTheme"/>.
    /// </summary>
    public static class UiKit
    {
        static Sprite sheen;
        static Material textMaterial, titleFaceMaterial, titleBackMaterial;
        static TMP_FontAsset displayFont;
        static bool displayFontMissing;
        static readonly System.Collections.Generic.Dictionary<Color32, Material> InkMaterials = new();

        public static UiTheme T => UiTheme.Current;

        // ---------------- Sprites ----------------

        /// <summary>Horizontal band, transparent → white → transparent, for the shine sweep.</summary>
        public static Sprite Sheen => sheen ? sheen : (sheen = MakeSheen());

        /// <summary>
        /// "Ink" of a colored block: the deep tone of its lip, used for the block's rim and its label's outline/shadow,
        /// so a green button is edged in deep green, a gold one in deep amber (never flat black).
        /// </summary>
        public static Color Ink(Color lip) => RampBottom(lip, 0.42f, T.hueShiftBottom);

        // The bevel body is 0.88 so the rim can be brighter; compensate so the face reads at its color.
        public static Color BevelTint(Color c) => new(Mathf.Min(1f, c.r * 1.12f), Mathf.Min(1f, c.g * 1.12f), Mathf.Min(1f, c.b * 1.12f), c.a);

        // ---------------- Color ramps (hue shift instead of white/black) ----------------

        const float Yellow = 60f / 360f;

        /// <summary>Moves hue <paramref name="h"/> (0..1) toward (sign &gt; 0) or away from (sign &lt; 0) yellow by up to <paramref name="deg"/>.</summary>
        static float ShiftHue(float h, float deg, float sign)
        {
            if (deg <= 0f) return h;
            float d = Mathf.Repeat(Yellow - h + 0.5f, 1f) - 0.5f; // shortest signed distance to yellow
            float step = deg / 360f;
            float delta = sign > 0f ? Mathf.Sign(d) * Mathf.Min(Mathf.Abs(d), step) : -Mathf.Sign(d == 0f ? 1f : d) * step;
            return Mathf.Repeat(h + delta, 1f);
        }

        /// <summary>Lighter tone of <paramref name="c"/>: brighter, slightly less saturated, hue nudged toward warm yellow.</summary>
        public static Color RampTop(Color c, float amount, float hueDeg)
        {
            if (amount <= 0f && hueDeg <= 0f) return c;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = ShiftHue(h, hueDeg, 1f);
            s *= 1f - amount * 0.45f;
            v = Mathf.Min(1f, v + (1f - v) * amount * 1.3f + amount * 0.08f);
            var o = Color.HSVToRGB(h, s, v);
            o.a = c.a;
            return o;
        }

        /// <summary>Deeper tone of <paramref name="c"/>: darker, more saturated, hue nudged away from yellow (cooler).</summary>
        public static Color RampBottom(Color c, float amount, float hueDeg)
        {
            if (amount <= 0f && hueDeg <= 0f) return c;
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = ShiftHue(h, hueDeg, -1f);
            if (s > 0.08f) s = Mathf.Min(1f, s + (1f - s) * amount * 1.6f);
            v *= 1f - amount;
            var o = Color.HSVToRGB(h, s, v);
            o.a = c.a;
            return o;
        }

        /// <summary>The theme's deep tone for a role color (for lips that weren't given one explicitly).</summary>
        public static Color Deep(Color c) => RampBottom(c, 0.38f, T.hueShiftBottom * 1.4f);

        static Sprite MakeSheen()
        {
            const int w = 64, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float t = Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                byte a = (byte)(Mathf.Pow(1f - t, 2f) * 255f);
                for (int y = 0; y < h; y++) px[y * w + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        // ---------------- Rects ----------------

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(Transform parent, string name, float inset = 0f)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
            return r;
        }

        // ---------------- Images ----------------

        public static Image Icon(Transform parent, Icon icon, Vector2 anchor, Vector2 pos, float size, Color? tint = null)
        {
            var r = Rect(parent, icon.ToString(), anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = UiIcons.Get(icon);
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        // ---------------- Text ----------------

        static Material BaseTextSource()
        {
            var a = Art.Assets;
            return T.textMaterial ? T.textMaterial
                : a && a.fontHud ? a.fontHud
                : a && a.fontOutline ? a.fontOutline
                : Font ? Font.material : null;
        }

        static Material MakeTextMaterial(string name, float outline, Color outlineColor, Color underlay, Vector2 offset, float dilate, float faceDilate,
            float softness = 0f)
        {
            var src = BaseTextSource();
            if (!src) return null;
            var m = new Material(src) { name = name };
            var df = DisplayFont;
            if (df && !T.textMaterial && df.material)
            {
                // Runtime display font: keep the shipped shader/keywords of the HUD material, take the atlas from the font.
                var fm = df.material;
                m.SetTexture(ShaderUtilities.ID_MainTex, fm.GetTexture(ShaderUtilities.ID_MainTex));
                m.SetFloat(ShaderUtilities.ID_GradientScale, fm.GetFloat(ShaderUtilities.ID_GradientScale));
                m.SetFloat(ShaderUtilities.ID_TextureWidth, fm.GetFloat(ShaderUtilities.ID_TextureWidth));
                m.SetFloat(ShaderUtilities.ID_TextureHeight, fm.GetFloat(ShaderUtilities.ID_TextureHeight));
                m.SetFloat(ShaderUtilities.ID_WeightNormal, fm.GetFloat(ShaderUtilities.ID_WeightNormal));
                m.SetFloat(ShaderUtilities.ID_WeightBold, fm.GetFloat(ShaderUtilities.ID_WeightBold));
            }
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            m.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, faceDilate);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, underlay);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, offset.x);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, offset.y);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, dilate);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, softness);
            return m;
        }

        /// <summary>Outline + hard (zero-softness) drop shadow, so numbers read on sand, asphalt and explosions alike.</summary>
        public static Material TextMaterial => textMaterial ? textMaterial
            : textMaterial = MakeTextMaterial("UiText (runtime)", T.outlineWidth, T.edge, T.edge, T.shadowOffset, T.shadowDilate, T.faceDilate);

        static Material worldTextMaterial;

        /// <summary>
        /// World-space numbers (damage, callouts) float over sand, concrete and explosions with no plate behind them:
        /// they keep a real outline + hard shadow.
        /// </summary>
        public static Material WorldTextMaterial => worldTextMaterial ? worldTextMaterial
            : worldTextMaterial = MakeTextMaterial("UiWorldText (runtime)", 0.22f, T.edge, T.edge, new Vector2(0f, -0.8f), 0.25f, T.faceDilate);

        /// <summary>Title face: deep indigo inner stroke (outline) + optional outer stroke (zero-offset underlay, off by default).</summary>
        static Material TitleFaceMaterial => titleFaceMaterial ? titleFaceMaterial
            : titleFaceMaterial = MakeTextMaterial("UiTitleFace (runtime)", T.titleInnerStroke, T.edge, T.titleOuterStroke, Vector2.zero,
                T.titleOuterDilate, T.faceDilate);

        /// <summary>Title back layer: fat dark silhouette, drawn offset down as the extruded depth.</summary>
        static Material TitleBackMaterial => titleBackMaterial ? titleBackMaterial
            : titleBackMaterial = MakeTextMaterial("UiTitleBack (runtime)", 0.3f, T.edge, T.edge, Vector2.zero, 0.85f, T.faceDilate + 0.1f);

        /// <summary>
        /// Chunky display font built at runtime (dynamic SDF atlas) from the TTF at Resources/<see cref="UiTheme.displayFontResource"/>,
        /// so no font asset has to be baked by hand. Null when the TTF is missing.
        /// </summary>
        public static TMP_FontAsset DisplayFont
        {
            get
            {
                // The runtime asset is destroyed when Play Mode ends while statics survive (domain reload is off), so
                // only a missing TTF is remembered.
                if (displayFont || displayFontMissing) return displayFont;
                var ttf = T.displayFontSource ? T.displayFontSource
                    : string.IsNullOrEmpty(T.displayFontResource) ? null : Resources.Load<UnityEngine.Font>(T.displayFontResource);
                displayFontMissing = !ttf;
                if (!ttf) return null;
                displayFont = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic);
                if (displayFont)
                {
                    displayFont.name = ttf.name + " (runtime SDF)";
                    // Anything the display font lacks (e.g. Cyrillic) falls back to the project font.
                    var fallback = Art.Assets ? Art.Assets.font : null;
                    if (fallback) displayFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
                }
                return displayFont;
            }
        }

        public static TMP_FontAsset Font => T.font ? T.font : DisplayFont ? DisplayFont : Art.Assets ? Art.Assets.font : null;

        /// <summary>Single-weight display fonts are already heavy: faux bold would only blur them.</summary>
        static FontStyles Weight => !T.font && DisplayFont ? FontStyles.Normal : FontStyles.Bold;

        /// <summary>
        /// Label material whose outline and hard shadow use <paramref name="ink"/> (the deep tone of the block the text
        /// sits on) instead of the global indigo: text on a green button is edged deep green.
        /// </summary>
        public static Material InkTextMaterial(Color ink)
        {
            Color32 k = ink;
            if (InkMaterials.TryGetValue(k, out var m) && m) return m;
            // Label on a colored block: outline + hard drop shadow in the block's own deep tone.
            m = MakeTextMaterial("UiInkText (runtime)", T.outlineWidth + 0.04f, ink, ink, T.shadowOffset * 1.25f, T.shadowDilate + 0.08f, T.faceDilate);
            InkMaterials[k] = m;
            return m;
        }

        /// <summary>Restyles <paramref name="t"/> for a block with lip color <paramref name="lip"/>.</summary>
        public static void InkLabel(TMP_Text t, Color lip)
        {
            if (!t) return;
            var m = InkTextMaterial(Ink(lip));
            if (m) t.fontSharedMaterial = m;
        }

        public static void Style(TMP_Text t, float size, Color color)
        {
            if (Font) t.font = Font;
            var m = TextMaterial;
            if (m) t.fontSharedMaterial = m;
            t.fontSize = size;
            t.fontStyle = Weight;
            t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
        }

        /// <summary>Per-character vertical color gradient (TMP vertex colors).</summary>
        public static void Gradient(TMP_Text t, Color top, Color bottom)
        {
            t.color = Color.white;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        /// <summary>Font and outline materials of a title saved in a prefab (the gradient is set separately).</summary>
        public static void StyleTitle(TitleText title)
        {
            Style(title.back, title.back.fontSize, T.edge);
            if (TitleBackMaterial) title.back.fontSharedMaterial = TitleBackMaterial;
            Style(title.face, title.face.fontSize, Color.white);
            if (TitleFaceMaterial) title.face.fontSharedMaterial = TitleFaceMaterial;
        }
    }
}
