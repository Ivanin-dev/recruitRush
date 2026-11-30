using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Slate track with a rounded fill that eases toward its value.</summary>
    public class ProgressBar : MonoBehaviour
    {
        public RectTransform fill;
        public Image fillImage;
        public float shown, target;
        public float speed = 0.6f;
        [SerializeField] float minFill;

        public void Set(float value, bool instant = false)
        {
            target = Mathf.Clamp01(value);
            if (instant) shown = target;
            Apply();
        }

        public void SetColor(Color c) => fillImage.color = UiKit.BevelTint(c);

        void Update()
        {
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * speed);
            Apply();
        }

        void Apply()
        {
            fill.gameObject.SetActive(shown > 0.001f);
            fill.anchorMax = new Vector2(Mathf.Max(minFill, shown), 1f);
        }
    }
}
