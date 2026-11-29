using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Colours a graphic from the theme according to its place in a block. The colour saved in the prefab is only the
    /// editor preview: at runtime the theme wins.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class ThemeGraphic : MonoBehaviour, IThemed
    {
        public enum Tone
        {
            /// <summary>The colour as it is.</summary>
            Plain,
            /// <summary>Raised face on the bevel sprite, with the vertical face gradient.</summary>
            Face,
            /// <summary>The colour as it is, with the face gradient.</summary>
            Gradient,
            /// <summary>3D bottom face.</summary>
            Lip,
            /// <summary>Rim: the deep ink of a lip colour.</summary>
            Ink,
            /// <summary>Soft drop shadow (theme shadow colour, no role).</summary>
            Shadow,
            /// <summary>Light cap over a button face (white, theme alpha, no role).</summary>
            Gloss
        }

        public ThemeColor color;
        public Tone tone;

        public void ApplyTheme(UiTheme t)
        {
            var graphic = GetComponent<Graphic>();
            Color c = t.Get(color);
            graphic.color = tone switch
            {
                Tone.Face => UiKit.BevelTint(c),
                Tone.Ink => UiKit.Ink(c),
                Tone.Shadow => new Color(t.shadow.r, t.shadow.g, t.shadow.b, t.dropShadowAlpha),
                Tone.Gloss => new Color(1f, 1f, 1f, t.glossAlpha),
                _ => c
            };
            var gradient = GetComponent<UiGradient>();
            if (!gradient) return;
            if (tone == Tone.Lip) gradient.hueBottom = t.hueShiftBottom * 0.5f;
            else
            {
                gradient.topLighten = t.faceTopLighten;
                gradient.bottomDarken = t.faceBottomDarken;
                gradient.hueTop = t.hueShiftTop;
                gradient.hueBottom = t.hueShiftBottom;
            }
        }
    }
}
