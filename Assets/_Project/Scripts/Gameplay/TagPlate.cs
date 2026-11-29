using TMPro;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// A floating label on a pill plate inside a prefab. The look (colours, heights, font) is set in the prefab;
    /// <see cref="Init"/> only changes the text and stretches the plate to fit it.
    /// </summary>
    public class TagPlate : MonoBehaviour
    {
        [SerializeField] TextMeshPro text;
        [SerializeField] Transform faceMid, lipMid;
        [Tooltip("Round ends, left then right.")]
        [SerializeField] Transform[] faceCaps, lipCaps;
        [Tooltip("Line height of the text in meters: sets the side padding around it.")]
        [SerializeField] float textHeight = 0.5f;
        [SerializeField] float maxWidth = 2f;

        public TextMeshPro Text => text;
        public bool IsWired => text && faceMid && lipMid && faceCaps is { Length: 2 } && lipCaps is { Length: 2 };

        public void Init(string value)
        {
            text.text = value;
            float w = Mathf.Min(maxWidth, text.GetPreferredValues(value, 100f, 10f).x + textHeight * 0.9f);
            w = Mathf.Max(w, textHeight * 1.8f);
            Stretch(faceMid, faceCaps, w);
            Stretch(lipMid, lipCaps, w);
        }

        static void Stretch(Transform mid, Transform[] caps, float width)
        {
            Vector3 s = mid.localScale;
            s.x = Mathf.Max(0f, width - s.y); // the caps are as wide as the plate is tall
            mid.localScale = s;
            for (int i = 0; i < caps.Length; i++)
            {
                Vector3 p = caps[i].localPosition;
                p.x = (i == 0 ? -0.5f : 0.5f) * s.x;
                caps[i].localPosition = p;
            }
        }
    }
}
