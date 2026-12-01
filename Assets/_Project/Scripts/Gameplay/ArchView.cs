using System;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>
    /// The arch of a gate prefab. Meshes saved in the prefab are used as they are at the authored width; a gate of
    /// another width gets procedural meshes of the same proportions and its pillar bases moved to the new legs.
    /// </summary>
    public class ArchView : MonoBehaviour
    {
        [Serializable]
        public class Skin
        {
            public Material frame, contour, fill;
            public bool IsWired => frame && contour;
        }

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] MeshRenderer frame, contour, fill;
        [Tooltip("Pillar bases and collars standing under the two legs.")]
        [SerializeField] Transform[] legParts;
        [SerializeField] ArchStatus status;

        [Header("Shape of the saved meshes (used when another width is needed)")]
        [SerializeField] float width = 7.2f;
        [SerializeField] float height = 3.1f;
        [SerializeField] float thickness = 0.32f;
        [SerializeField] float depth = 0.34f;

        MaterialPropertyBlock mpb;
        float flash;
        Vector3 baseScale;
        ArchView pair;

        /// <summary>The gate is on its way out (taken, or the pair of a taken one) and counts for nothing any more.</summary>
        public bool Leaving { get; private set; }

        /// <summary>Links the two gates of a pick: taking one sends the other away too.</summary>
        public static void Pair(ArchView a, ArchView b)
        {
            a.pair = b;
            b.pair = a;
        }

        /// <summary>The squad took this gate: it flashes and bursts away, its pair sinks into the road.</summary>
        public void Take()
        {
            if (Leaving) return;
            flash = 1.5f;
            Color c = contour.sharedMaterial.GetColor(BaseColorId);
            Vector3 top = transform.position + Vector3.up * height;
            for (int i = -1; i <= 1; i++) Fx.Sparks(top + Vector3.right * (i * width * 0.35f), c, 10);
            Leave(true);
            if (pair) pair.Leave(false);
        }

        void Leave(bool taken)
        {
            if (Leaving) return;
            Leaving = true;
            GateExit.Play(transform.parent, taken); // the whole gate: arch, value plate and number
        }

        void Awake() => baseScale = transform.localScale;

        /// <summary>Widens and heightens the arch by <paramref name="s"/>, relative to the prefab's own scale.</summary>
        public void Punch(float s) => transform.localScale = Vector3.Scale(baseScale, new Vector3(s, s, 1f));

        public ArchStatus Status => status;
        public bool IsWired => frame && contour && PrefabParts.All(legParts);

        /// <summary>Adapts the arch to <paramref name="newWidth"/> meters between the centers of the legs.</summary>
        public void Fit(float newWidth)
        {
            if (Mathf.Abs(newWidth - width) < 0.01f) return;
            width = newWidth;
            float r = width * 0.5f;
            float ry = Mathf.Min(r, height * 0.42f);
            float legTop = height - ry;
            float inset = thickness * 0.5f + 0.02f;
            SetMesh(frame, ArchKit.FrameMesh(r, ry, legTop, thickness, depth));
            SetMesh(contour, ArchKit.FrameMesh(r - inset, Mathf.Max(0.2f, ry - inset), legTop, 0.09f, depth * 0.55f));
            if (fill) SetMesh(fill, ArchKit.FillMesh(r - inset - 0.04f, Mathf.Max(0.2f, ry - inset - 0.04f), legTop));
            foreach (var part in legParts)
            {
                Vector3 p = part.localPosition;
                p.x = Mathf.Sign(p.x) * r;
                part.localPosition = p;
            }
        }

        static void SetMesh(MeshRenderer r, Mesh mesh) => r.GetComponent<MeshFilter>().sharedMesh = mesh;

        /// <summary>Switches to <paramref name="skin"/>; a change of status flashes the contour.</summary>
        public void SetStatus(ArchStatus s, Skin skin, bool flashOnChange = true)
        {
            if (s != status && flashOnChange) flash = 1f;
            status = s;
            frame.sharedMaterial = skin.frame;
            contour.sharedMaterial = skin.contour;
            if (fill) fill.sharedMaterial = skin.fill;
        }

        /// <summary>Call every frame: pulse for negative gates and the flash after a status change / hit.</summary>
        public void Tick(float dt, float hit = 0f)
        {
            flash = Mathf.Max(flash - dt * 3f, hit);
            bool pulse = status == ArchStatus.Negative;
            if (!pulse && flash <= 0f)
            {
                if (mpb != null)
                {
                    contour.SetPropertyBlock(null);
                    mpb = null;
                }
                return;
            }
            mpb ??= new MaterialPropertyBlock();
            Color c = contour.sharedMaterial.GetColor(BaseColorId);
            float k = 1.4f + (pulse ? (Mathf.Sin(Time.time * 7f) * 0.5f + 0.5f) * 1.6f : 0f) + flash * 3f;
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(EmissionId, c * k);
            contour.SetPropertyBlock(mpb);
        }
    }
}
