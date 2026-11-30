using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Gives a label the theme's font, colour and outline material. The editor shows the project font; the theme's
    /// display font replaces it at runtime. Size, alignment and layout come from the prefab.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ThemeText : MonoBehaviour, IThemed
    {
        public ThemeColor color = ThemeColor.TextMain;
        [Tooltip("On a coloured block: outline and shadow in the deep tone of the block's lip.")]
        public bool inked;
        public ThemeColor lip;
        [Tooltip("Keep the transparency set in the prefab.")]
        public bool keepAlpha;

        public void ApplyTheme(UiTheme t)
        {
            var label = GetComponent<TMP_Text>();
            // Style() also resets the layout options; those belong to the prefab.
            var wrapping = label.textWrappingMode;
            var overflow = label.overflowMode;
            var tint = t.Get(color);
            if (keepAlpha) tint.a = label.color.a;
            UiKit.Style(label, label.fontSize, tint);
            label.textWrappingMode = wrapping;
            label.overflowMode = overflow;
            if (inked) UiKit.InkLabel(label, t.Get(lip));
        }
    }
}
