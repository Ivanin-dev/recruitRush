using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Coins that burst out of a point and arc into the coin counter, ticking it as each one lands.</summary>
    public class CoinFlight : MonoBehaviour
    {
        struct Coin
        {
            public RectTransform rect;
            public Vector2 from, mid, to;
            public float t;
        }

        readonly List<Coin> coins = new();
        RectTransform space;
        Action<int> onLand;
        Action onDone;

        public static CoinFlight Create(RectTransform space)
        {
            var f = space.gameObject.AddComponent<CoinFlight>();
            f.space = space;
            return f;
        }

        public bool Busy => coins.Count > 0;

        /// <summary>Launches <paramref name="n"/> coins; <paramref name="land"/> gets the index of each landing coin.</summary>
        public void Launch(RectTransform from, RectTransform to, int n, Action<int> land, Action done)
        {
            onLand = land;
            onDone = done;
            Vector2 a = Local(from), b = Local(to);
            for (int i = 0; i < n; i++)
            {
                var img = UiKit.Icon(space, Icon.Coin, new Vector2(0.5f, 0.5f), a, 72f);
                img.gameObject.SetActive(false);
                Vector2 burst = a + UnityEngine.Random.insideUnitCircle * 140f;
                coins.Add(new Coin
                {
                    rect = img.rectTransform, from = burst,
                    mid = Vector2.Lerp(burst, b, 0.5f) + new Vector2(UnityEngine.Random.Range(-220f, 60f), 180f),
                    to = b, t = -i * 0.055f
                });
            }
            if (n == 0) done?.Invoke();
        }

        Vector2 Local(RectTransform r)
        {
            Vector3 world = r.TransformPoint(r.rect.center);
            return space.InverseTransformPoint(world);
        }

        void Update()
        {
            if (coins.Count == 0) return;
            float dt = Time.unscaledDeltaTime / UiTheme.Current.coinFlyDuration;
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                var c = coins[i];
                c.t += dt;
                coins[i] = c;
                if (c.t < 0f) continue;
                c.rect.gameObject.SetActive(true);
                float k = Mathf.Clamp01(c.t);
                float e = Ease.InOutQuad(k);
                c.rect.anchoredPosition = Vector2.Lerp(Vector2.Lerp(c.from, c.mid, e), Vector2.Lerp(c.mid, c.to, e), e);
                c.rect.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(0.4f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 0.75f, k));
                if (k < 1f) continue;
                Destroy(c.rect.gameObject);
                coins.RemoveAt(i);
                onLand?.Invoke(coins.Count);
                if (coins.Count == 0)
                {
                    var d = onDone;
                    onDone = null;
                    d?.Invoke();
                }
            }
        }
    }
}
