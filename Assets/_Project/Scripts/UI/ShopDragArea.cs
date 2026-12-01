using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RecruitRush
{
    /// <summary>
    /// A strip that reports one finger's drag and taps in its own units. The shop carousel listens to it; the cards
    /// under it need no handlers of their own. Needs a graphic with raycasts on.
    /// </summary>
    public class ShopDragArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [Tooltip("A finger that moved less than this (canvas units) made a tap, not a drag.")]
        [SerializeField] float tapSlop = 24f;

        public event Action Pressed;
        /// <summary>Horizontal movement since the last report, in this rect's units.</summary>
        public event Action<float> Dragged;
        /// <summary>The finger left; the argument is its horizontal speed in units per second (0 after a tap).</summary>
        public event Action<float> Released;
        /// <summary>Comes after <see cref="Released"/>, with whatever was under the finger when it went down.</summary>
        public event Action<GameObject> Tapped;

        int pointer;
        bool held;
        float lastX, travel, speed, movedAt;
        GameObject target;

        void OnDisable() => held = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (held) return; // a second finger
            held = true;
            pointer = e.pointerId;
            target = e.pointerCurrentRaycast.gameObject;
            lastX = LocalX(e);
            travel = speed = 0f;
            movedAt = Time.unscaledTime;
            Pressed?.Invoke();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!held || e.pointerId != pointer) return;
            float x = LocalX(e), dx = x - lastX;
            lastX = x;
            travel += Mathf.Abs(dx);
            speed = Mathf.Lerp(speed, dx / Mathf.Max(Time.unscaledTime - movedAt, 1f / 120f), 0.5f);
            movedAt = Time.unscaledTime;
            Dragged?.Invoke(dx);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!held || e.pointerId != pointer) return;
            held = false;
            bool tap = travel < tapSlop;
            // A finger that stopped before lifting does not flick.
            Released?.Invoke(tap || Time.unscaledTime - movedAt > 0.1f ? 0f : speed);
            if (tap) Tapped?.Invoke(target);
        }

        float LocalX(PointerEventData e) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position,
                e.pressEventCamera, out var p)
                ? p.x
                : lastX;
    }
}
