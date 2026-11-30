using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Tactile press: squash to <see cref="UiTheme.pressScale"/> in <see cref="UiTheme.pressDuration"/>, push the face onto
    /// its lip, then spring back with an EaseOutBack bounce on release. Works on unscaled time (pause menus).
    /// </summary>
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        enum Phase { Idle, Down, Release }

        public RectTransform face;
        public float faceDrop;
        public bool haptic = true;

        Phase phase;
        float t, startScale = 1f, startDrop;
        float scale = 1f, drop;
        Vector2 faceRestMin, faceRestMax;
        Selectable selectable;
        Vector3 restScale = Vector3.one;

        void Awake()
        {
            selectable = GetComponent<Selectable>();
            restScale = transform.localScale;
            if (face)
            {
                faceRestMin = face.offsetMin;
                faceRestMax = face.offsetMax;
            }
        }

        void OnDisable()
        {
            phase = Phase.Idle;
            Apply(1f, 0f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (selectable && !selectable.IsInteractable()) return;
            Begin(Phase.Down);
            if (haptic) Haptics.Light();
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (phase == Phase.Down) Begin(Phase.Release);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (phase == Phase.Down) Begin(Phase.Release);
        }

        void Begin(Phase p)
        {
            phase = p;
            t = 0f;
            startScale = scale;
            startDrop = drop;
            enabled = true;
        }

        void Update()
        {
            var th = UiTheme.Current;
            t += Time.unscaledDeltaTime;
            switch (phase)
            {
                case Phase.Down:
                {
                    float k = Ease.OutQuad(Mathf.Clamp01(t / th.pressDuration));
                    Apply(Mathf.Lerp(startScale, th.pressScale, k), Mathf.Lerp(startDrop, faceDrop, k));
                    break;
                }
                case Phase.Release:
                {
                    float k = Mathf.Clamp01(t / th.releaseDuration);
                    Apply(Mathf.LerpUnclamped(startScale, 1f, Ease.OutBack(k, th.releaseOvershoot)),
                        Mathf.Lerp(startDrop, 0f, Ease.OutQuad(k)));
                    if (k >= 1f) phase = Phase.Idle;
                    break;
                }
                default:
                    enabled = false;
                    break;
            }
        }

        void Apply(float s, float d)
        {
            scale = s;
            drop = d;
            transform.localScale = Vector3.Scale(restScale, new Vector3(s, s, 1f));
            if (face)
            {
                face.offsetMin = faceRestMin - new Vector2(0f, d);
                face.offsetMax = faceRestMax - new Vector2(0f, d);
            }
        }
    }
}
