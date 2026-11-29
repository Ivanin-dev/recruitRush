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
        [Tooltip("Buttons saved in a prefab take these colours from the theme.")]
        public bool themed;
        public ThemeColor faceColor = ThemeColor.SlateFace, lipColor = ThemeColor.SlateLip;
        Color face, lip;
        bool interactable = true;

        public void ApplyTheme(UiTheme t)
        {
            if (!themed) return;
            face = t.Get(faceColor);
            lip = t.Get(lipColor);
        }

        public static TactileButton Create(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
            Color face, Color lip, string text, float fontSize, Action onClick, float lipHeight = -1f, float corner = -1f)
        {
            var th = UiTheme.Current;
            if (lipHeight < 0f) lipHeight = th.buttonLip;
            var root = UiKit.Rect(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, size);
            // Invisible, stable hit area (the face moves when pressed) that also covers the lip.
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            var body = UiKit.Stretch(root, "Body");
            var b = root.gameObject.AddComponent<TactileButton>();
            b.block = UiKit.Lipped(body, "Block", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, face, lip, lipHeight, corner);
            b.body = body;
            b.content = UiKit.Stretch(b.block.face, "Content");
            if (!string.IsNullOrEmpty(text)) b.label = UiKit.Label(b.content, "Label", text, fontSize, th.textMain);
            b.face = face;
            b.lip = lip;

            b.button = root.gameObject.AddComponent<Button>();
            b.button.transition = Selectable.Transition.None;
            b.button.targetGraphic = hit;
            if (onClick != null) b.button.onClick.AddListener(() => onClick());

            var press = root.gameObject.AddComponent<PressFeedback>();
            press.face = b.block.face;
            press.faceDrop = lipHeight * th.pressSink;

            b.pulse = body.gameObject.AddComponent<Pulse>();
            b.pulse.amplitude = th.affordPulseAmp;
            b.pulse.speed = th.affordPulseSpeed;
            b.pulse.enabled = false;
            return b;
        }

        public void SetColors(Color faceColor, Color lipColor)
        {
            face = faceColor;
            lip = lipColor;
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
