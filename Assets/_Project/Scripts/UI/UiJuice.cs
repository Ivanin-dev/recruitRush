using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RecruitRush
{
    public static class Ease
    {
        public static float OutQuad(float x) => 1f - (1f - x) * (1f - x);
        public static float OutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
        public static float InOutQuad(float x) => x < 0.5f ? 2f * x * x : 1f - Mathf.Pow(-2f * x + 2f, 2f) * 0.5f;

        public static float OutBack(float x, float s = 1.70158f)
        {
            float m = x - 1f;
            return 1f + (s + 1f) * m * m * m + s * m * m;
        }
    }

    /// <summary>Flashes a graphic to a color and eases it back to its base color.</summary>
    public class GraphicFlash : MonoBehaviour
    {
        public Graphic target;
        public Color baseColor;
        Color flash;
        float t = 1f, duration = 0.3f;

        public static GraphicFlash On(Graphic g)
        {
            var f = g.GetComponent<GraphicFlash>();
            if (!f)
            {
                f = g.gameObject.AddComponent<GraphicFlash>();
                f.target = g;
                f.baseColor = g.color;
            }
            return f;
        }

        public void SetBase(Color c)
        {
            baseColor = c;
            if (t >= 1f) target.color = c;
        }

        public void Flash(Color c, float seconds = -1f)
        {
            flash = c;
            duration = seconds > 0f ? seconds : UiTheme.Current.flashDuration;
            t = 0f;
            target.color = c;
            enabled = true;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime / duration;
            target.color = Color.Lerp(flash, baseColor, Ease.InOutQuad(Mathf.Clamp01(t)));
            if (t >= 1f) enabled = false;
        }
    }

    /// <summary>Short horizontal shake for "you lost something".</summary>
    public class Shake : MonoBehaviour
    {
        Vector3 rest;
        float t = 1f, strength;
        bool hasRest;

        public static void Play(Transform target, float strength, bool rectSpace = true)
        {
            var s = target.GetComponent<Shake>();
            if (!s) s = target.gameObject.AddComponent<Shake>();
            if (!s.hasRest || s.t >= 1f)
            {
                s.rest = target.localPosition;
                s.hasRest = true;
            }
            s.strength = strength;
            s.t = 0f;
            s.enabled = true;
        }

        void Update()
        {
            t += Time.unscaledDeltaTime / 0.25f;
            float k = Mathf.Clamp01(t);
            transform.localPosition = rest + Vector3.right * (Mathf.Sin(k * Mathf.PI * 6f) * strength * (1f - k));
            if (k >= 1f)
            {
                transform.localPosition = rest;
                enabled = false;
            }
        }
    }

    /// <summary>
    /// Periodic diagonal light sweep across a face. The face is masked to its own (rounded) shape, so the band never
    /// spills outside. Starts at a random phase so neighbouring buttons don't flash in sync.
    /// </summary>
    public class Shine : MonoBehaviour
    {
        RectTransform face, band;
        Image bandImage;
        float t;

        public static Shine Add(RectTransform face)
        {
            var existing = face.GetComponentInChildren<Shine>(true);
            if (existing) return existing;
            var th = UiTheme.Current;
            if (th.shineAlpha <= 0f) return null; // sweep disabled in the theme
            var mask = face.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            var r = UiKit.Rect(face, "Shine", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 600f));
            r.localRotation = Quaternion.Euler(0f, 0f, -22f);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = UiKit.Sheen;
            img.color = new Color(1f, 1f, 1f, th.shineAlpha);
            img.raycastTarget = false;
            var s = r.gameObject.AddComponent<Shine>();
            s.face = face;
            s.band = r;
            s.bandImage = img;
            s.t = -Random.Range(0.2f, th.shineInterval);
            return s;
        }

        public void SetActive(bool on)
        {
            enabled = on;
            bandImage.enabled = on;
        }

        void Update()
        {
            var th = UiTheme.Current;
            t += Time.unscaledDeltaTime;
            if (t > th.shineInterval) t -= th.shineInterval + th.shineDuration;
            float w = face.rect.width;
            band.sizeDelta = new Vector2(Mathf.Max(60f, face.rect.height * 0.55f), face.rect.height * 2.4f);
            if (t < 0f || t > th.shineDuration)
            {
                bandImage.enabled = false;
                return;
            }
            bandImage.enabled = true;
            float k = Ease.InOutQuad(t / th.shineDuration);
            float half = w * 0.5f + band.sizeDelta.x;
            band.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, k), 0f);
        }
    }

    /// <summary>Breathing soft glow behind a card ("you can afford this").</summary>
    public class GlowPulse : MonoBehaviour
    {
        public Image glow;
        float phase;

        void OnEnable()
        {
            phase = Random.value * Mathf.PI;
            if (glow) glow.enabled = true;
        }

        void OnDisable()
        {
            if (glow) glow.enabled = false;
        }

        void Update()
        {
            var th = UiTheme.Current;
            phase += Time.unscaledDeltaTime * th.glowPulseSpeed;
            float k = (Mathf.Sin(phase) + 1f) * 0.5f;
            var c = th.affordGlow;
            c.a = Mathf.Lerp(th.glowMin, th.glowMax, k);
            glow.color = c;
        }
    }
}
