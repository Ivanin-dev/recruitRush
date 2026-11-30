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
