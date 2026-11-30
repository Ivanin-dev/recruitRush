using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Gives a world-space text the theme's font, colour and outline material. The editor shows the project font; the
    /// theme's display font replaces it at runtime. Size and layout come from the prefab.
    /// To give a text its own font, material or colour instead, remove this component.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class ThemeWorldText : MonoBehaviour, IThemed
    {
        [Tooltip("Wins over the colour on the text. Callouts are coloured by the event instead.")]
        public ThemeColor color = ThemeColor.TextMain;

        public void ApplyTheme(UiTheme t)
        {
            var label = GetComponent<TMP_Text>();
            // The material carries the display font's atlas, so the font has to change together with it.
            var font = UiKit.Font;
            if (font) label.font = font;
            var material = UiKit.WorldTextMaterial; // outline and shadow tuned for meters, not the UI's pixel scale
            if (material) label.fontSharedMaterial = material;
            label.color = t.Get(color);
        }
    }
}
