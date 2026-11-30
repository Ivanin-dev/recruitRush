using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Square buff icon with a small multiplier tag; flashes and punches when it levels up.</summary>
    public class BuffBadge : MonoBehaviour
    {
        public RectTransform visual, tagRect;
        public Image flash;
        public TextMeshProUGUI tagText;
        string lastTag;

        /// <summary>Shows the badge with <paramref name="tagValue"/>; flashes when the value changed since last time.</summary>
        public void Set(string tagValue, bool visible)
        {
            bool wasVisible = gameObject.activeSelf;
            gameObject.SetActive(visible);
            if (!visible) return;
            bool changed = lastTag != null && lastTag != tagValue;
            lastTag = tagValue;
            tagText.text = tagValue;
            var w = tagText.GetPreferredValues(tagValue).x + 30f;
            tagRect.sizeDelta = new Vector2(Mathf.Max(62f, w), tagRect.sizeDelta.y);
            if (changed || !wasVisible) Punch();
        }

        public void Punch()
        {
            var th = UiTheme.Current;
            Pop.Play(visual, th.badgePunch);
            Pop.Play(tagRect, 1.5f);
            GraphicFlash.On(flash).Flash(new Color(1f, 1f, 1f, 0.85f));
            flash.GetComponent<GraphicFlash>().baseColor = new Color(1f, 1f, 1f, 0f);
        }
    }
}
