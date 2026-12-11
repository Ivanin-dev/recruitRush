using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// The two territories of the map and the front between them, as one mesh: ours below a wavy line, the enemy's
    /// above, a blue and a red stripe along it.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class FrontLineGraphic : MaskableGraphic
    {
        const int Points = 96;
        const float HalfWidth = 1100f, Reach = 2400f; // past any screen edge, tablets included

        [SerializeField] Color ours = new(0.66f, 0.78f, 0.93f);
        [SerializeField] Color enemy = new(0.87f, 0.67f, 0.58f);
        [SerializeField] Color oursStripe = new(0.16f, 0.48f, 1f);
        [SerializeField] Color enemyStripe = new(0.95f, 0.24f, 0.24f);
        [SerializeField] float stripe = 14f;
        [SerializeField] float wave = 34f;

        float height;
        float seed;

        public void Set(float atHeight, float shape)
        {
            height = atHeight;
            seed = shape;
            SetVerticesDirty();
        }

        float Line(float x) => height + wave * (Mathf.Sin(x * 0.011f + seed * 1.7f) + 0.45f * Mathf.Sin(x * 0.029f + seed * 4.1f));

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Band(vh, -Reach, 0f, ours, true, false);
            Band(vh, 0f, Reach, enemy, false, true);
            Band(vh, -stripe, 0f, oursStripe, false, false);
            Band(vh, 0f, stripe, enemyStripe, false, false);
        }

        /// <summary>A strip between two offsets from the line; a fixed edge is at that height instead.</summary>
        void Band(VertexHelper vh, float from, float to, Color tint, bool flatBottom, bool flatTop)
        {
            int first = vh.currentVertCount;
            for (int i = 0; i <= Points; i++)
            {
                float x = Mathf.Lerp(-HalfWidth, HalfWidth, i / (float)Points), y = Line(x);
                vh.AddVert(new Vector2(x, flatBottom ? from : y + from), tint, Vector2.zero);
                vh.AddVert(new Vector2(x, flatTop ? to : y + to), tint, Vector2.zero);
            }
            for (int i = 0; i < Points; i++)
            {
                int a = first + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
