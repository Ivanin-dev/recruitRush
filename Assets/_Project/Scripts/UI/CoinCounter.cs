using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Currency pill: coin icon inside the left padding (same proportion as every other coin) + a big rolling number.</summary>
    public class CoinCounter : MonoBehaviour, IThemed
    {
        public RectTransform icon, visual;
        public RollingCounter counter;

        public static CoinCounter Create(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            var th = UiTheme.Current;
            var root = UiKit.Rect(parent, "Coins", anchor, pivot, pos, th.coinPill);
            var cc = root.gameObject.AddComponent<CoinCounter>();
            cc.visual = UiKit.Stretch(root, "Visual");
            var block = UiKit.Lipped(cc.visual, "Pill", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, th.coinPill,
                th.slateFace, th.slateLip, 8f, th.coinPill.y * 0.5f, false); // chunky lip like the pause button, no soft shadow (read as a grey slab on the light road)
            float iconSize = th.coinPill.y * th.coinIconScale;
            float pad = (th.coinPill.y - iconSize) * 0.5f + 4f;
            var text = UiKit.Label(block.face, "Value", "0", th.hudNumber, th.goldText, TextAlignmentOptions.MidlineRight);
            text.rectTransform.offsetMin = new Vector2(pad + iconSize + th.iconGap, 0f);
            text.rectTransform.offsetMax = new Vector2(-th.buttonPadding * 0.75f, 2f);
            cc.icon = UiKit.Icon(block.face, Icon.Coin, new Vector2(0f, 0.5f), new Vector2(pad + iconSize * 0.5f, 0f), iconSize).rectTransform;

            cc.counter = root.gameObject.AddComponent<RollingCounter>();
            cc.counter.text = text;
            cc.counter.punchTarget = cc.visual;
            cc.counter.punchScale = th.coinPunch;
            cc.counter.baseColor = th.goldText;
            cc.counter.upColor = Color.white;
            cc.counter.downColor = th.red;
            cc.counter.flashColors = true;
            return cc;
        }

        public void ApplyTheme(UiTheme t)
        {
            counter.baseColor = t.goldText;
            counter.upColor = Color.white;
            counter.downColor = t.red;
        }

        public void Set(int coins, bool instant) => counter.Set(coins, instant);

        /// <summary>A coin just landed: bounce the icon.</summary>
        public void Bump() => Pop.Play(icon, 1.35f);
    }
}
