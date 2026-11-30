using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Coin icon + value laid out as one centered group, with the same gap on every screen.</summary>
    public class CoinTag : MonoBehaviour
    {
        public Image icon;
        public TextMeshProUGUI text;
        /// <summary>0 = centered group; 1 = right-aligned against the parent's right padding (HUD counter).</summary>
        public float align;
        public float padding;

        public void Set(string value, bool showIcon = true)
        {
            var th = UiTheme.Current;
            text.text = value;
            icon.gameObject.SetActive(showIcon);
            float tw = text.GetPreferredValues(value).x;
            float gap = showIcon ? th.iconGap : 0f;
            float iw = showIcon ? icon.rectTransform.rect.width : 0f;
            float total = iw + gap + tw;
            var parent = (RectTransform)transform;
            float left = align > 0.5f ? parent.rect.width * 0.5f - padding - total : -total * 0.5f;
            icon.rectTransform.anchoredPosition = new Vector2(left + iw * 0.5f, 0f);
            text.rectTransform.anchoredPosition = new Vector2(left + iw + gap, 0f);
            text.rectTransform.sizeDelta = new Vector2(tw + 4f, text.rectTransform.sizeDelta.y);
        }
    }
}
