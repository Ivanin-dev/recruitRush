using UnityEngine;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Everything outside a rounded hole, in the graphic's own color, with a soft edge and an optional outline round
    /// the hole. With a transparent color it is just the outline (the tap ripple).
    /// </summary>
    public class SpotlightGraphic : MaskableGraphic
    {
        const int CornerSteps = 8;
        const float Far = 8000f; // the outer edge: past any screen corner

        [SerializeField] float radius = 60f;
        [SerializeField] float feather = 28f;
        [SerializeField] Color outline = Color.white;
        [SerializeField] float outlineWidth = 8f;

        Rect hole;
        float outlineAlpha = 1f;

        /// <param name="area">The hole, in this graphic's local coordinates.</param>
        public void Set(Rect area, float outlineFade = 1f)
        {
            if (hole == area && Mathf.Approximately(outlineAlpha, outlineFade)) return;
            hole = area;
            outlineAlpha = outlineFade;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (color.a > 0f)
            {
                Color clear = color;
                clear.a = 0f;
                Ring(vh, 0f, clear, feather, color);
                Ring(vh, feather, color, Far, color);
            }
            Color line = outline;
            line.a *= outlineAlpha;
            if (outlineWidth > 0f && line.a > 0f) Ring(vh, 0f, line, outlineWidth, line);
        }

        void Ring(VertexHelper vh, float inner, Color innerColor, float outer, Color outerColor)
        {
            int n = 4 * (CornerSteps + 1), first = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                vh.AddVert(Point(i, inner), innerColor, Vector2.zero);
                vh.AddVert(Point(i, outer), outerColor, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int a = first + i * 2, b = first + (i + 1) % n * 2;
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
            }
        }

        /// <summary>Point <paramref name="i"/> of the hole's rounded outline grown by <paramref name="grow"/>.</summary>
        Vector2 Point(int i, float grow)
        {
            int corner = i / (CornerSteps + 1);
            float r = Mathf.Min(radius, Mathf.Min(hole.width, hole.height) * 0.5f);
            float angle = (corner * 90f + i % (CornerSteps + 1) * 90f / CornerSteps) * Mathf.Deg2Rad;
            var center = new Vector2(corner is 0 or 3 ? hole.xMax - r : hole.xMin + r, corner < 2 ? hole.yMax - r : hole.yMin + r);
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (r + grow);
        }
    }
}
