using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// Occasional hop: every <see cref="period"/> seconds the target jumps up a little with a squash on landing.
    /// Calm by design: one short move every few seconds, not a constant pulse. Works on unscaled time.
    /// </summary>
    public class IdleHop : MonoBehaviour
    {
        public float period = 4.5f;
        public float height = 16f;
        const float HopTime = 0.42f;
        float t;
        Vector3 rest, restScale;
        bool hasRest;

        void OnEnable()
        {
            if (!hasRest)
            {
                rest = transform.localPosition;
                restScale = transform.localScale;
                hasRest = true;
            }
        }

        void OnDisable()
        {
            if (!hasRest) return;
            transform.localPosition = rest;
            transform.localScale = restScale;
        }

        /// <summary>Delays the first hop (stagger several hopping elements so they never jump together).</summary>
        public void Offset(float seconds) => t = -seconds;

        bool hopping;

        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (t >= period) t -= period;
            if (t >= 0f && t < HopTime)
            {
                hopping = true;
                Apply(t / HopTime);
            }
            else if (hopping)
            {
                // Land exactly once, so other effects on this transform (shake on a failed buy) aren't overridden.
                hopping = false;
                transform.localPosition = rest;
                transform.localScale = restScale;
            }
        }

        void Apply(float k)
        {
            // Up and down on a sine arc; squash briefly on take-off and landing.
            float y = Mathf.Sin(k * Mathf.PI) * height;
            float squash = k < 0.15f ? Mathf.Sin(k / 0.15f * Mathf.PI) * 0.06f : k > 0.85f ? Mathf.Sin((k - 0.85f) / 0.15f * Mathf.PI) * 0.06f : 0f;
            transform.localPosition = rest + new Vector3(0f, y, 0f);
            transform.localScale = Vector3.Scale(restScale, new Vector3(1f + squash, 1f - squash, 1f));
        }
    }
}
