using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Chunky 3D button, no outline: tinted shadow, deep lip (bottom face), hue-shifted gradient face with a top
    /// highlight. Pressing sinks the face onto the lip. Hierarchy:
    /// Root (hit area, PressFeedback) → Body (Pulse) → Shadow / Lip / Face → Content.
    /// </summary>
    public class TactileButton : MonoBehaviour, IThemed
    {
        public Button button;
        public Block block;
        public RectTransform body, content;
        public TextMeshProUGUI label;
        public Pulse pulse;
        [Tooltip("Face and lip take the theme colours below (they win over ThemeGraphic on those two). " +
                 "Off: the colours saved in the prefab stay.")]
        public bool themed;
        public ThemeColor faceColor = ThemeColor.SlateFace, lipColor = ThemeColor.SlateLip;
        Color face, lip;
        bool interactable = true, coloured;

        /// <summary>The references a button saved in a prefab needs at runtime.</summary>
        public bool IsWired => button && block.face && block.faceImage && block.lipImage && body && content && pulse;

        public void ApplyTheme(UiTheme t)
        {
            if (!themed) return;
            face = t.Get(faceColor);
            lip = t.Get(lipColor);
            coloured = true;
        }

        public void SetColors(Color faceColor, Color lipColor)
        {
            face = faceColor;
            lip = lipColor;
            coloured = true;
            Refresh();
        }

        public void SetInteractable(bool on)
        {
            interactable = on;
            button.interactable = on;
            Refresh();
        }

        public void SetPulse(bool on) => pulse.enabled = on;

        public Shine shine;

        /// <summary>Periodic light sweep across the face (PLAY, affordable upgrades, collect).</summary>
        public void SetShine(bool on)
        {
            if (!shine)
            {
                if (!on) return;
                shine = Shine.Add(block.face);
                if (!shine) return;
            }
            shine.SetActive(on);
        }

        public void OnClick(Action a)
        {
            button.onClick.RemoveAllListeners();
            if (a != null) button.onClick.AddListener(() => a());
        }

        void Refresh()
        {
            if (!coloured) return;
            var th = UiTheme.Current;
            Color l = interactable ? lip : th.slateLip;
            block.SetColors(interactable ? face : th.slateFace, l);
            InkTexts(content, l);
        }

        void Start() => Refresh(); // labels added to Content after Create get the button's ink too

        /// <summary>Outlines every label on this button's face in the button's ink (skips labels inside nested blocks).</summary>
        static void InkTexts(RectTransform content, Color lip)
        {
            if (!content) return;
            foreach (var t in content.GetComponentsInChildren<TMP_Text>(true))
            {
                bool nested = false;
                for (var p = t.transform.parent; p && p != content; p = p.parent)
                    if (p.name == "Face") { nested = true; break; }
                if (!nested) UiKit.InkLabel(t, lip);
            }
        }
    }
}
