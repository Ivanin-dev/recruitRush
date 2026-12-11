using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The freeze-frame hint: a dimmed screen with a lit hole on the thing that matters and a hand showing the gesture.
    /// No words. Look lives in Prefabs/UI/Tutorial.prefab. Never blocks touches: the game reads them itself.
    /// </summary>
    public class TutorialView : MonoBehaviour, IScreenPrefab
    {
        public enum Gesture { SwipeBoth, SwipeLeft, SwipeRight, Tap }

        [Header("Prefab parts")]
        [SerializeField] CanvasGroup group;
        [SerializeField] SpotlightGraphic dim;
        [Tooltip("Outline that spreads from the fingertip on a tap.")]
        [SerializeField] SpotlightGraphic ripple;
        [SerializeField] RectTransform hand, arrowLeft, arrowRight;

        [Header("Motion")]
        [SerializeField] float swipeRange = 220f;
        [SerializeField] float swipeSeconds = 1.1f;
        [SerializeField] float tapSeconds = 0.8f;
        [SerializeField] float padding = 36f;

        Gesture gesture;
        float time;
        Vector2 handRest;

        public bool IsWired => group && dim && ripple && hand && arrowLeft && arrowRight;

        void Awake() => handRest = hand.anchoredPosition;

        public static TutorialView Create(RectTransform root)
        {
            var v = Instantiate(Art.Assets.tutorial, root);
            v.name = "Tutorial";
            Themes.Apply(v.transform);
            v.gameObject.SetActive(false);
            return v;
        }

        public void Show(Gesture g)
        {
            gesture = g;
            time = 0f;
            group.alpha = 0f;
            gameObject.SetActive(true);
            arrowLeft.gameObject.SetActive(g is Gesture.SwipeBoth or Gesture.SwipeLeft);
            arrowRight.gameObject.SetActive(g is Gesture.SwipeBoth or Gesture.SwipeRight);
            ripple.gameObject.SetActive(g == Gesture.Tap);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Keeps the lit hole on <paramref name="screenRect"/> (pixels).</summary>
        public void Spotlight(Rect screenRect)
        {
            var rt = dim.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenRect.min, null, out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenRect.max, null, out var max);
            dim.Set(Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding));
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;
            group.alpha = Mathf.Clamp01(time / 0.2f);
            if (gesture == Gesture.Tap) Tap();
            else Swipe();
        }

        void Swipe()
        {
            float k = Mathf.Repeat(time / swipeSeconds, 1f);
            float x = gesture == Gesture.SwipeBoth
                ? Mathf.Sin(time / swipeSeconds * Mathf.PI) * swipeRange
                : Mathf.Lerp(-0.4f, 1f, Ease.OutQuad(k)) * swipeRange * (gesture == Gesture.SwipeLeft ? -1f : 1f);
            hand.anchoredPosition = handRest + new Vector2(x, 0f);
            hand.localScale = Vector3.one;
            float nudge = 1f + 0.15f * Mathf.Sin(time * 8f);
            arrowLeft.localScale = arrowRight.localScale = Vector3.one * nudge;
        }

        void Tap()
        {
            float k = Mathf.Repeat(time / tapSeconds, 1f);
            // Finger goes down in the first quarter, the ripple spreads from it, then the hand lifts.
            float press = k < 0.25f ? k / 0.25f : Mathf.Clamp01(1f - (k - 0.25f) / 0.35f);
            hand.anchoredPosition = handRest + new Vector2(0f, -24f * press);
            hand.localScale = Vector3.one * (1f - 0.14f * press);
            float spread = Mathf.Clamp01((k - 0.25f) / 0.6f);
            float r = Mathf.Lerp(20f, 170f, Ease.OutQuad(spread));
            ripple.Set(new Rect(-r, -r, r * 2f, r * 2f), k < 0.25f ? 0f : 1f - spread);
        }
    }
}
