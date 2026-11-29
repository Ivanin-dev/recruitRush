using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>Gentle idle "breathing" used to say "tap me" (affordable upgrades, primary buttons).</summary>
    public class Pulse : MonoBehaviour
    {
        public float amplitude = 0.035f;
        public float speed = 4.5f;
        float phase;

        void OnEnable() => phase = 0f;

        void OnDisable() => transform.localScale = Vector3.one;

        void Update()
        {
            phase += Time.unscaledDeltaTime * speed;
            float s = 1f + Mathf.Sin(phase) * amplitude;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
