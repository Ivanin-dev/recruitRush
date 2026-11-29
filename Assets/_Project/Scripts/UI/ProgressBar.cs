using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Slate track with a rounded fill that eases toward its value.</summary>
    public class ProgressBar : MonoBehaviour
    {
        public RectTransform fill;
        public Image fillImage;
        public float shown, target;
        public float speed = 0.6f;
        [SerializeField] float minFill;

        public static ProgressBar Create(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color fillColor)
        {
            var th = UiTheme.Current;
            var root = UiKit.Rect(parent, name, anchor, pivot, pos, size);
            // Recessed groove: inner shadow on top, light rim at the bottom. No outline.
            UiKit.Well(UiKit.Stretch(root, "Track"), th.slateTrack, size.y * 0.5f);

            var bar = root.gameObject.AddComponent<ProgressBar>();
            bar.fill = UiKit.Stretch(root, "Fill", 3f);
            bar.fill.anchorMax = new Vector2(0f, 1f);
            bar.fillImage = UiKit.Img(bar.fill, UiKit.BevelTint(fillColor), UiKit.Bevel, (size.y - 6f) * 0.5f);
            UiKit.FaceGradient(bar.fillImage);
            bar.minFill = (size.y - 6f) / Mathf.Max(1f, size.x - 6f); // keeps the rounded ends from folding over
            bar.speed = th.progressSpeed;
            bar.Set(0f, true);
            return bar;
        }

        public void Set(float value, bool instant = false)
        {
            target = Mathf.Clamp01(value);
            if (instant) shown = target;
            Apply();
        }

        public void SetColor(Color c) => fillImage.color = UiKit.BevelTint(c);

        void Update()
        {
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * speed);
            Apply();
        }

        void Apply()
        {
            fill.gameObject.SetActive(shown > 0.001f);
            fill.anchorMax = new Vector2(Mathf.Max(minFill, shown), 1f);
        }
    }
}
