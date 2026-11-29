using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush
{
    /// <summary>Status of a gate: a negative one pulses to invite shooting it up.</summary>
    public enum ArchStatus
    {
        /// <summary>Plus gate / buff: green.</summary>
        Positive,
        /// <summary>Minus gate: red, glow pulses to invite shooting it up.</summary>
        Negative,
        /// <summary>Own squad reinforcement: blue.</summary>
        Squad,
        /// <summary>Bonus / reward: gold.</summary>
        Bonus
    }

    /// <summary>
    /// Procedural meshes of the gate arches (rounded frame, one draw, and the translucent fill). The gate prefabs hold
    /// saved copies; <see cref="ArchView"/> asks for new ones when a gate has another width.
    /// </summary>
    public static class ArchKit
    {
        static readonly Dictionary<long, Mesh> Frames = new();
        static readonly Dictionary<long, Mesh> Fills = new();

        // ---------------- Meshes ----------------

        const int ArcSegments = 18;

        /// <summary>Centerline of the arch: up the left leg, over an elliptical top, down the right leg.</summary>
        static List<Vector2> Path(float r, float ry, float legTop)
        {
            var pts = new List<Vector2> { new(-r, 0f), new(-r, legTop) };
            for (int i = 1; i < ArcSegments; i++)
            {
                float a = Mathf.PI * (1f - i / (float)ArcSegments);
                pts.Add(new Vector2(Mathf.Cos(a) * r, legTop + Mathf.Sin(a) * ry));
            }
            pts.Add(new Vector2(r, legTop));
            pts.Add(new Vector2(r, 0f));
            return pts;
        }

        static long Key(params float[] v)
        {
            long k = 17;
            foreach (float f in v) k = k * 31 + Mathf.RoundToInt(f * 100f);
            return k;
        }

        /// <summary>Rectangular tube swept along the arch path (flat-shaded sides, no caps: the feet sit in the bases).</summary>
        public static Mesh FrameMesh(float r, float ry, float legTop, float thick, float deep)
        {
            long key = Key(r, ry, legTop, thick, deep);
            if (Frames.TryGetValue(key, out var cached) && cached) return cached;

            var path = Path(r, ry, legTop);
            int n = path.Count;
            var normals2 = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 t = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                normals2[i] = new Vector2(-t.y, t.x); // outward (path runs left → over → right)
            }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            float h = thick * 0.5f, d = deep * 0.5f;

            // Four sides: outer, inner, front (-z, faces the camera), back.
            for (int side = 0; side < 4; side++)
            {
                int start = verts.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = path[i], nn = normals2[i];
                    Vector3 o = new(p.x + nn.x * h, p.y + nn.y * h, 0f);
                    Vector3 inn = new(p.x - nn.x * h, p.y - nn.y * h, 0f);
                    Vector3 a, b, faceN;
                    switch (side)
                    {
                        case 0: a = o + Vector3.back * d; b = o + Vector3.forward * d; faceN = new Vector3(nn.x, nn.y, 0f); break;
                        case 1: a = inn + Vector3.forward * d; b = inn + Vector3.back * d; faceN = new Vector3(-nn.x, -nn.y, 0f); break;
                        case 2: a = inn + Vector3.back * d; b = o + Vector3.back * d; faceN = Vector3.back; break;
                        default: a = o + Vector3.forward * d; b = inn + Vector3.forward * d; faceN = Vector3.forward; break;
                    }
                    verts.Add(a);
                    verts.Add(b);
                    norms.Add(faceN);
                    norms.Add(faceN);
                }
                for (int i = 0; i < n - 1; i++)
                {
                    int a0 = start + i * 2, b0 = a0 + 1, a1 = a0 + 2, b1 = a0 + 3;
                    AddTri(tris, verts, norms[a0], a0, a1, b0);
                    AddTri(tris, verts, norms[a0], b0, a1, b1);
                }
            }

            var mesh = new Mesh { name = "ArchFrame" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Frames[key] = mesh;
            return mesh;
        }

        /// <summary>Flat fill of the arch opening, facing the camera (-z).</summary>
        public static Mesh FillMesh(float r, float ry, float legTop)
        {
            long key = Key(r, ry, legTop);
            if (Fills.TryGetValue(key, out var cached) && cached) return cached;
            var path = Path(r, ry, legTop);
            int n = path.Count;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var p in path) verts.Add(new Vector3(p.x, p.y, 0f));
            var norms = new List<Vector3>();
            for (int i = 0; i < n; i++) norms.Add(Vector3.back);
            // The shape is mirror-symmetric: stitch point i (left half) to its mirror n-1-i (right half).
            for (int i = 0; i < n / 2 - 1; i++)
            {
                int l0 = i, l1 = i + 1, r0 = n - 1 - i, r1 = n - 2 - i;
                AddTri(tris, verts, Vector3.back, l0, l1, r0);
                AddTri(tris, verts, Vector3.back, l1, r1, r0);
            }
            if (n % 2 == 1) AddTri(tris, verts, Vector3.back, n / 2 - 1, n / 2, n / 2 + 1); // apex
            var mesh = new Mesh { name = "ArchFill" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Fills[key] = mesh;
            return mesh;
        }

        /// <summary>Adds a triangle wound so it faces <paramref name="want"/> (Unity: front face normal = cross(b-a, c-a)).</summary>
        static void AddTri(List<int> tris, List<Vector3> v, Vector3 want, int a, int b, int c)
        {
            Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(n, want) >= 0f)
            {
                tris.Add(a);
                tris.Add(b);
                tris.Add(c);
            }
            else
            {
                tris.Add(a);
                tris.Add(c);
                tris.Add(b);
            }
        }
    }
}
