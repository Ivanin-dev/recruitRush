using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RecruitRush
{
    /// <summary>
    /// Vertical gradient baked into vertex colors (works on sliced images, keeps rounded corners and batching):
    /// the top gets brighter and warmer, the bottom deeper and cooler (hue + saturation shift, see
    /// <see cref="UiKit.RampTop"/>), never a fade to white or black. Alpha can fade top→bottom.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UiGradient : BaseMeshEffect
    {
        [Range(0f, 1f)] public float topLighten = 0.15f;
        [Range(0f, 1f)] public float bottomDarken = 0.25f;
        [Tooltip("Degrees the top hue moves toward yellow.")]
        [Range(0f, 40f)] public float hueTop;
        [Tooltip("Degrees the bottom hue moves away from yellow.")]
        [Range(0f, 40f)] public float hueBottom;
        [Range(0f, 1f)] public float alphaTop = 1f;
        [Range(0f, 1f)] public float alphaBottom = 1f;

        static readonly System.Collections.Generic.List<UIVertex> Verts = new();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Verts.Clear();
            vh.GetUIVertexStream(Verts);
            float min = float.MaxValue, max = float.MinValue;
            foreach (var v in Verts)
            {
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float h = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < Verts.Count; i++)
            {
                var v = Verts[i];
                float t = (v.position.y - min) / h;
                Color c = v.color;
                Color top = UiKit.RampTop(c, topLighten, hueTop);
                Color bottom = UiKit.RampBottom(c, bottomDarken, hueBottom);
                Color o = Color.Lerp(bottom, top, t);
                o.a = c.a * Mathf.Lerp(alphaBottom, alphaTop, t);
                v.color = o;
                Verts[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(Verts);
        }
    }
}
