using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Number that rolls toward its target instead of snapping (ease-out, longer for bigger jumps), punches its
    /// container and flashes up/down colors on change.
    /// </summary>
    public class RollingCounter : MonoBehaviour
    {
        public TMP_Text text;
        public string prefix = "";
        public string suffix = "";
        public bool compact = true;
        /// <summary>Optional: render through a coin tag so icon + number stay centered as the number grows.</summary>
        public CoinTag coinTag;
        public Transform punchTarget;
        public float punchScale = 1.2f;
        public Color baseColor = Color.white;
        public Color upColor = Color.white;
        public Color downColor = Color.white;
        public bool flashColors;

        double from, to, shown;
        float t, dur, flashT = 1f;
        long lastRendered = long.MinValue;
        Color flashColor;

        public int Value => (int)to;
        public bool Rolling => shown != to;

        public void Set(int value, bool instant = false, bool punch = true)
        {
            if (instant)
            {
                from = to = shown = value;
                Render(true);
                return;
            }
            if (value == (int)to) return;
            bool up = value > to;
            from = shown;
            to = value;
            t = 0f;
            var th = UiTheme.Current;
            dur = Mathf.Min(th.counterMaxDuration, th.counterDuration + Mathf.Log10(Mathf.Abs((float)(to - from)) + 1f) * 0.18f);
            if (punch && punchTarget) Pop.Play(punchTarget, punchScale);
            if (flashColors)
            {
                flashColor = up ? upColor : downColor;
                flashT = 0f;
            }
            enabled = true;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (shown != to)
            {
                t += dt;
                float k = dur > 0f ? Ease.OutCubic(Mathf.Clamp01(t / dur)) : 1f;
                shown = k >= 1f ? to : from + (to - from) * k;
                Render(false);
            }
            if (flashColors && flashT < 1f)
            {
                flashT += dt / UiTheme.Current.flashDuration;
                text.color = Color.Lerp(flashColor, baseColor, Ease.InOutQuad(Mathf.Clamp01(flashT)));
            }
            if (shown == to && (!flashColors || flashT >= 1f)) enabled = false;
        }

        void Render(bool force)
        {
            long v = (long)System.Math.Round(shown);
            if (!force && v == lastRendered) return;
            lastRendered = v;
            string s = prefix + Format(v, compact) + suffix;
            if (coinTag) coinTag.Set(s);
            else if (text) text.text = s;
        }

        public static string Format(long v, bool compact)
        {
            if (!compact || System.Math.Abs(v) < 10000) return v.ToString();
            if (System.Math.Abs(v) < 1000000) return (v / 1000f).ToString(v < 100000 ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture) + "K";
            return (v / 1000000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "M";
        }
    }
}
