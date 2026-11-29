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

        public static BuffBadge Create(Transform parent, Icon icon, Color face, Color lip)
        {
            var th = UiTheme.Current;
            float s = th.buffSize;
            var root = UiKit.Rect(parent, "Buff" + icon, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(s, s));
            var badge = root.gameObject.AddComponent<BuffBadge>();
            badge.visual = UiKit.Stretch(root, "Visual");
            var block = UiKit.Lipped(badge.visual, "Block", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s),
                face, lip, 7f, 18f);
            UiKit.Icon(block.face, icon, new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), s * 0.72f);
            badge.flash = UiKit.Img(UiKit.Stretch(block.face, "Flash"), new Color(1f, 1f, 1f, 0f), UiKit.Rounded, 18f);

            badge.tagRect = UiKit.Lipped(badge.visual, "Tag", new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(70f, 38f),
                th.green, th.greenDark, 4f, 14f).root;
            badge.tagText = UiKit.Label(badge.tagRect, "Text", "", th.buffTag, th.textMain);
            UiKit.InkLabel(badge.tagText, th.greenDark);
            root.gameObject.SetActive(false);
            return badge;
        }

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
