using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The UI palette, text style and motion timings, in one asset. Sizes and layout live in the prefabs (Prefabs/UI).
    /// Create it with Assets → Create → Recruit Rush → UI Theme and keep it at Resources/UiTheme so it's picked up
    /// at runtime; without an asset the defaults below are used. Icon slots are optional: leave them empty to keep
    /// the sprites set in the prefabs, drop your own art in to replace them everywhere.
    /// </summary>
    [CreateAssetMenu(menuName = "Recruit Rush/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        static UiTheme current;

        public static UiTheme Current
        {
            get
            {
                if (current) return current;
                current = Resources.Load<UiTheme>("UiTheme");
                if (!current)
                {
                    current = CreateInstance<UiTheme>();
                    current.hideFlags = HideFlags.DontSave;
                }
                return current;
            }
        }

        // ---------------- Palette ----------------
        // One color = one role. Each role has a body (face) and a hue-shifted deep tone (lip = the 3D bottom face).
        // Face gradients shift hue + saturation (UiKit.RampTop / RampBottom) instead of mixing in white or black.
        [Header("Panels: deep indigo (never charcoal)")]
        public Color slateFace = Hex(0x2B3A86);
        public Color slateDeep = Hex(0x223075);
        public Color slateLip = Hex(0x161F57);
        public Color slateTrack = Hex(0x111848);
        [Tooltip("Ink: text outline, title extrusion. Deep indigo, not black.")]
        public Color edge = Hex(0x141A44);
        [Tooltip("Full-screen dim under modals (victory / defeat / pause).")]
        public Color dim = new(0.055f, 0.075f, 0.2f, 0.84f);
        [Tooltip("Tint + alpha of the soft drop shadow under blocks.")]
        public Color shadow = new(0.05f, 0.07f, 0.24f, 0.42f);

        [Header("Text")]
        public Color textMain = Color.white;
        public Color textMuted = Hex(0xBFCBF0);

        [Header("Own squad / level: saturated blue")]
        public Color blue = Hex(0x2A7BFF);
        public Color blueDark = Hex(0x2A3FC4);

        [Header("Positive / main action / plus gates: juicy green")]
        public Color green = Hex(0x3FCB2E);
        public Color greenDark = Hex(0x1E8A3A);

        [Header("Enemies / danger / damage: bright red-coral")]
        public Color red = Hex(0xF23D3D);
        public Color redDark = Hex(0xA8173F);
        [Tooltip("Boss warning banners.")]
        public Color orange = Hex(0xFF6A3D);

        [Header("Currency / rewards / x2: bright gold-amber")]
        public Color gold = Hex(0xFFB21E);
        public Color goldDark = Hex(0xD06A0A);
        public Color goldText = Hex(0xFFE066);

        // ---------------- Typography ----------------
        [Header("Type (font + outline/shadow material)")]
        [Tooltip("Optional: a baked TMP font asset. Wins over the display font below.")]
        public TMPro.TMP_FontAsset font;
        [Tooltip("Display font TTF turned into a dynamic SDF font at runtime. Empty = load from Resources/displayFontResource.")]
        public Font displayFontSource;
        [Tooltip("Resources path of the display TTF (Archivo Black, SIL OFL; Lilita One also ships). Empty + no source = GameAssets.font.")]
        public string displayFontResource = "Fonts/LilitaOne-Regular";
        [Tooltip("Optional: font material with OUTLINE_ON + UNDERLAY_ON. Empty = GameAssets.fontHud.")]
        public Material textMaterial;
        [Range(0f, 0.5f)] public float outlineWidth = 0.2f;
        [Range(-1f, 1f)] public float faceDilate = 0.18f;
        [Tooltip("Hard drop shadow (underlay) offset in SDF units; softness is forced to 0.")]
        public Vector2 shadowOffset = new(0f, -0.8f);
        [Range(0f, 1f)] public float shadowDilate = 0.2f;

        // ---------------- Layout ----------------
        [Header("Layout")]
        public float gap = 16f;
        [Tooltip("Gap between an icon and its text (coin + price etc.).")]
        public float iconGap = 12f;

        // ---------------- Depth / materials ----------------
        [Header("Depth: hue-shifted gradient, top highlight, drop shadow")]
        [Tooltip("Top of faces: brighter, a bit less saturated, hue nudged toward warm yellow.")]
        [Range(0f, 0.6f)] public float faceTopLighten = 0.18f;
        [Tooltip("Bottom of faces: deeper and more saturated, hue nudged away from yellow (cooler).")]
        [Range(0f, 0.6f)] public float faceBottomDarken = 0.1f;
        [Tooltip("Hue shift in degrees toward yellow at the top of faces.")]
        [Range(0f, 30f)] public float hueShiftTop = 12f;
        [Tooltip("Hue shift in degrees away from yellow at the bottom of faces and lips.")]
        [Range(0f, 30f)] public float hueShiftBottom = 10f;
        [Tooltip("Alpha of the hard-edged light cap over the upper half of button faces.")]
        [Range(0f, 0.6f)] public float glossAlpha = 0.18f;
        [Range(0f, 1f)] public float dropShadowAlpha = 0.42f;

        [Header("Titles (logo, VICTORY!, DEFEAT)")]
        public Color titleGoldTop = Hex(0xFFF27A);
        public Color titleGoldBottom = Hex(0xFF9A1A);
        public Color titleSilverTop = Hex(0xFFFFFF);
        public Color titleSilverBottom = Hex(0xBFD4FF);
        [Tooltip("Optional outer stroke around the inner stroke; transparent = off (the clean default).")]
        public Color titleOuterStroke = new(1f, 1f, 1f, 0f);
        [Range(0f, 0.5f)] public float titleInnerStroke = 0.18f;
        [Range(0f, 1f)] public float titleOuterDilate = 0.5f;

        [Header("Motion: shine")]
        public float shineInterval = 2.6f;
        public float shineDuration = 0.55f;
        [Range(0f, 1f)] public float shineAlpha = 0f;

        // ---------------- Motion ----------------
        [Header("Motion: buttons")]
        public float pressScale = 0.96f;
        public float pressDuration = 0.08f;
        public float releaseDuration = 0.26f;
        [Tooltip("EaseOutBack overshoot strength for the release bounce.")]
        public float releaseOvershoot = 2.4f;

        [Header("Motion: counters & badges")]
        public float counterDuration = 0.45f;
        public float counterMaxDuration = 1.1f;
        public float badgePunch = 1.4f;
        public float flashDuration = 0.35f;

        [Header("Motion: feedback")]
        public float bannerDuration = 1.4f;
        public float damageLife = 0.75f;
        public float damageRise = 1.5f;
        [Tooltip("Seconds between damage numbers on the same target (hits in between are summed).")]
        public float damageInterval = 0.3f;
        public int damageMaxActive = 18;
        public float calloutLife = 1.15f;
        public float squadPunchGain = 1.3f;
        public float squadPunchLoss = 0.86f;
        public float coinFlyDuration = 0.62f;

        // ---------------- Sprites ----------------
        [Header("Icon overrides (optional)")]
        public Sprite coinIcon;
        public Sprite soldierIcon;
        public Sprite damageIcon;
        public Sprite rateIcon;
        public Sprite weaponIcon;
        public Sprite bossIcon;
        public Sprite giftIcon;
        public Sprite playIcon;
        public Sprite pauseIcon;

        public static Color Hex(int rgb) =>
            new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
