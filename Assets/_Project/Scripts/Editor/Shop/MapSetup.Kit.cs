using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    public static partial class MapSetup
    {
        // Mesh kit: custom surfaces (lofts, tubes, lathes) with optional smooth shading, one colour per triangle.
        sealed partial class AirfieldModels
        {
            readonly List<(Vector3 a, Vector3 b, Vector3 c, string col, int surf, float smooth)> tris = new();
            int surf;
            System.Random rng;
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            void Tri(string col, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, float smooth)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) return;
                if (Vector3.Dot(n, outward) < 0f) { var t = b; b = c; c = t; }
                tris.Add((a, b, c, col, surf, smooth));
            }
            Vector3 Mid(Vector3[] r) { var s = Vector3.zero; foreach (var p in r) s += p; return s / r.Length; }

            // Surface through closed rings; faces look away from the line through the ring centres (or towards it: inward).
            void Loft(string col, List<Vector3[]> rings, float smooth = 0f, bool capA = true, bool capB = true,
                System.Func<Vector3, string> paint = null, bool inward = false)
            {
                surf++;
                for (int i = 0; i + 1 < rings.Count; i++)
                {
                    var a = rings[i]; var b = rings[i + 1];
                    var inside = (Mid(a) + Mid(b)) * 0.5f;
                    for (int j = 0; j < a.Length; j++)
                    {
                        int k = (j + 1) % a.Length;
                        var m1 = (a[j] + a[k] + b[k]) / 3f; var m2 = (a[j] + b[k] + b[j]) / 3f;
                        var quad = (a[j] + a[k] + b[k] + b[j]) * 0.25f;
                        string c = paint != null ? paint(quad) : col;
                        Tri(c, a[j], a[k], b[k], inward ? inside - m1 : m1 - inside, smooth);
                        Tri(c, a[j], b[k], b[j], inward ? inside - m2 : m2 - inside, smooth);
                    }
                }
                for (int e = 0; e < 2; e++)
                {
                    if (e == 0 ? !capA : !capB) continue;
                    var r = rings[e == 0 ? 0 : rings.Count - 1];
                    var nb = rings[e == 0 ? 1 : rings.Count - 2];
                    var m = Mid(r); var dir = m - Mid(nb);
                    if (inward) dir = -dir;
                    for (int j = 0; j < r.Length; j++)
                    {
                        var q = (m + r[j] + r[(j + 1) % r.Length]) / 3f;
                        Tri(paint != null ? paint(q) : col, m, r[j], r[(j + 1) % r.Length], dir, smooth);
                    }
                }
            }
            // Superellipse ring in the plane given by two axes; e = 2 is an ellipse, higher is squarer with round corners.
            Vector3[] Ring(Vector3 centre, Vector3 u, Vector3 v, float ru, float rv, int sides, float e = 2f)
            {
                var o = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float t = (i + 0.5f) / sides * Mathf.PI * 2f, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    o[i] = centre + u * (Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / e) * ru) + v * (Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2f / e) * rv);
                }
                return o;
            }
            // Round tube swept along a path, one continuous surface.
            void Tube(string col, Vector3[] p, float r0, float r1 = -1f, int sides = 6, bool caps = true, System.Func<Vector3, string> paint = null)
            {
                if (r1 < 0f) r1 = r0;
                var rings = new List<Vector3[]>();
                var side = Vector3.zero;
                for (int i = 0; i < p.Length; i++)
                {
                    var d = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                    if (i == 0) side = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    else side = Vector3.ProjectOnPlane(side, d).normalized;
                    var up = Vector3.Cross(d, side);
                    float r = Mathf.Lerp(r0, r1, i / (float)(p.Length - 1));
                    rings.Add(Ring(p[i], side, up, r, r, sides));
                }
                Loft(col, rings, 50f, caps, caps, paint);
            }
            Vector3[] Bez(Vector3 a, Vector3 c, Vector3 b, int n = 8)
            {
                var o = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n; o[i] = Vector3.Lerp(Vector3.Lerp(a, c, t), Vector3.Lerp(c, b, t), t); }
                return o;
            }
            // Body of revolution around the local Y of q; profile = (radius, height) pairs from the bottom to the top.
            void Lathe(string col, Vector3 at, Quaternion q, int sides, float smooth, params float[] prof)
            {
                surf++;
                for (int i = 0; i + 3 < prof.Length; i += 2)
                {
                    float r0 = prof[i], y0 = prof[i + 1], r1 = prof[i + 2], y1 = prof[i + 3];
                    for (int j = 0; j < sides; j++)
                    {
                        float t0 = j / (float)sides * Mathf.PI * 2f, t1 = (j + 1) / (float)sides * Mathf.PI * 2f, tm = (t0 + t1) * 0.5f;
                        Vector3 d0 = V(Mathf.Cos(t0), 0, Mathf.Sin(t0)), d1 = V(Mathf.Cos(t1), 0, Mathf.Sin(t1)), dm = V(Mathf.Cos(tm), 0, Mathf.Sin(tm));
                        var outward = q * (dm * (y1 - y0) + Vector3.up * -(r1 - r0));
                        Vector3 a = at + q * (d0 * r0 + Vector3.up * y0), b = at + q * (d1 * r0 + Vector3.up * y0);
                        Vector3 c = at + q * (d1 * r1 + Vector3.up * y1), d = at + q * (d0 * r1 + Vector3.up * y1);
                        Tri(col, a, b, c, outward, smooth); Tri(col, a, c, d, outward, smooth);
                    }
                }
            }
            void Torus(string col, Vector3 at, Quaternion q, float big, float small, int sides = 16, int cross = 10)
            {
                var rings = new List<Vector3[]>();
                for (int i = 0; i <= sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    var radial = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    var ring = new Vector3[cross];
                    for (int j = 0; j < cross; j++)
                    {
                        float b = (j + 0.5f) / cross * Mathf.PI * 2f;
                        ring[j] = at + q * (radial * (big + Mathf.Cos(b) * small) + Vector3.up * Mathf.Sin(b) * small);
                    }
                    rings.Add(ring);
                }
                Loft(col, rings, 50f, false, false);
            }
            // Cushion-like body: round corners seen from above, round top and bottom edges. Origin at the middle of the bottom.
            void SoftBox(string col, Vector3 at, Vector3 size, Quaternion q, float edge = 0.08f, float square = 5f, float bulge = 0f, int sides = 20, bool light = false)
            {
                float x = size.x * 0.5f, z = size.z * 0.5f, h = size.y;
                edge = Mathf.Min(edge, h * 0.45f);
                var rings = new List<Vector3[]>();
                void Add(float y, float inset)
                {
                    var r = Ring(V(0, y, 0), Vector3.right, Vector3.forward, x - inset, z - inset, sides, square);
                    for (int i = 0; i < r.Length; i++) r[i] = at + q * r[i];
                    rings.Add(r);
                }
                if (light) { Add(0, edge * 0.7f); Add(edge * 0.7f, 0); Add(h - edge * 0.7f, 0); Add(h, edge * 0.7f); }
                else { Add(0, edge); Add(edge * 0.35f, edge * 0.3f); Add(edge, 0); Add(h - edge, 0); Add(h - edge * 0.35f, edge * 0.3f); Add(h, edge); }
                if (bulge > 0f) Add(h + bulge, Mathf.Min(x, z) * 0.55f);
                Loft(col, rings, 50f);
            }
            int Mark() => tris.Count;
            // Moves everything added since the mark.
            void Move(int from, Matrix4x4 m)
            {
                for (int i = from; i < tris.Count; i++)
                {
                    var t = tris[i];
                    tris[i] = (m.MultiplyPoint3x4(t.a), m.MultiplyPoint3x4(t.b), m.MultiplyPoint3x4(t.c), t.col, t.surf, t.smooth);
                }
            }
            // Turns the part since the mark and puts its lowest point at the given height, over (at.x, at.z).
            void Pose(int from, Quaternion q, Vector3 at, float sink = 0f)
            {
                Move(from, Matrix4x4.Rotate(q));
                float low = float.MaxValue;
                for (int i = from; i < tris.Count; i++) low = Mathf.Min(low, Mathf.Min(tris[i].a.y, Mathf.Min(tris[i].b.y, tris[i].c.y)));
                Move(from, Matrix4x4.Translate(V(at.x, at.y - low - sink, at.z)));
            }
            // Builds a mesh with one palette UV per colour and normals smoothed inside each surface up to its angle
            // (smooth < 0: lit like level ground). Equal vertices are shared.
            Mesh Bake(string name, List<string> colors, int grid)
            {
                var sums = new Dictionary<(int, Vector3Int), List<Vector3>>();
                Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
                foreach (var t in tris)
                {
                    if (t.smooth <= 0f) continue;
                    var n = Vector3.Cross(t.b - t.a, t.c - t.a);
                    foreach (var p in new[] { t.a, t.b, t.c })
                    {
                        var k = (t.surf, Key(p));
                        if (!sums.TryGetValue(k, out var l)) sums[k] = l = new List<Vector3>();
                        l.Add(n);
                    }
                }
                var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>();
                var shared = new Dictionary<(Vector3Int, Vector3Int, int), int>();
                var indices = new List<int>();
                foreach (var t in tris)
                {
                    var face = Vector3.Cross(t.b - t.a, t.c - t.a).normalized;
                    int c = colors.IndexOf(t.col);
                    if (c < 0) { c = colors.Count; colors.Add(t.col); }
                    var uv = new Vector2((c % grid + 0.5f) / grid, (c / grid + 0.5f) / grid);
                    foreach (var p in new[] { t.a, t.b, t.c })
                    {
                        var n = t.smooth < 0f ? Vector3.up : face;
                        if (t.smooth > 0f)
                        {
                            float limit = Mathf.Cos(t.smooth * Mathf.Deg2Rad);
                            var s = Vector3.zero;
                            foreach (var other in sums[(t.surf, Key(p))]) if (Vector3.Dot(other.normalized, face) >= limit) s += other;
                            if (s.sqrMagnitude > 1e-12f) n = s.normalized;
                        }
                        var key = (Key(p), Key(n), c);
                        if (!shared.TryGetValue(key, out int index))
                        {
                            shared[key] = index = verts.Count;
                            verts.Add(p); normals.Add(n); uvs.Add(uv);
                        }
                        indices.Add(index);
                    }
                }
                var mesh = new Mesh { name = name };
                if (verts.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uvs);
                mesh.SetTriangles(indices, 0); mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
