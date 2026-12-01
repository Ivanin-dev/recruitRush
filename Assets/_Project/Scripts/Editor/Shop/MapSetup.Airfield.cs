using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    public static partial class MapSetup
    {
        /// <summary>The airfield models, each a function that fills the triangle list of the mesh kit.</summary>
        sealed partial class AirfieldModels
        {
            // The order and the seeds are those of the approved draft: changing either reshapes the random details.
            public static readonly string[] Names =
            {
                "Hangar", "Windsock", "SingleBarrel", "BarrelGroup", "BarrelStack", "SandbagArc", "CrateStack", "Tarp",
                "Wheels", "Propeller", "TailWreck", "WingWreck", "Tuft", "Stones"
            };

            /// <summary>The mesh of model <paramref name="index"/>; its colours are added to the shared palette list.</summary>
            public Mesh Build(int index, List<string> colors, int grid)
            {
                System.Action[] builders =
                {
                    Hangar, Windsock, SingleBarrel, BarrelGroup, BarrelStack, SandbagArc, CrateStack, Tarp,
                    Wheels, Propeller, TailWreck, WingWreck, Tuft, Stones
                };
                tris.Clear();
                surf = 0;
                rng = new System.Random(11 + index);
                builders[index]();
                return Bake("Air_" + Names[index], colors, grid);
            }

            // Palette: muted (HSL saturation up to about 30 %), no red or blue, values below the light road.
            string metal = "#8D8975", metal2 = "#7C7863", patch = "#6F684E", frame = "#55533A", inner = "#31271A", concrete = "#7B705C";
            string olive = "#686747", olive2 = "#525036", belly = "#8E8770", cream = "#A39877", ochre = "#99814C", steel = "#62594A", rubber = "#44382C";
            string wood = "#6F593C", wood2 = "#8A7350", rope = "#52442F", bag = "#85734F", bag2 = "#756445", cloth = "#6F6947", cloth2 = "#5D573C";

            void Barrel(Vector3 at, Quaternion q, string body, string band)
            {
                Lathe(body, at, q, 12, 40f, 0f, 0.02f, 0.37f, 0.02f, 0.41f, 0.05f, 0.40f, 0.09f, 0.40f, 0.34f, 0.435f, 0.37f, 0.40f, 0.40f);
                Lathe(band, at, q, 12, 40f, 0.40f, 0.40f, 0.40f, 0.76f);
                Lathe(body, at, q, 12, 40f, 0.40f, 0.76f, 0.435f, 0.79f, 0.40f, 0.82f, 0.40f, 1.09f, 0.41f, 1.13f, 0.375f, 1.16f, 0.35f, 1.14f, 0.34f, 1.11f, 0f, 1.12f);
                Lathe(steel, at + q * V(0.17f, 1.11f, 0.08f), q, 6, 40f, 0.07f, 0f, 0.065f, 0.05f, 0f, 0.055f);
            }
            void Bag(Vector3 at, float yaw, float len = 0.82f)
            {
                var q = Quaternion.Euler(R(-3, 3), yaw + R(-6, 6), R(-3, 3));
                float[] t = { -0.5f, -0.43f, -0.22f, 0.2f, 0.43f, 0.5f };
                float[] w = { 0.6f, 0.8f, 0.98f, 0.97f, 0.8f, 0.6f };
                float[] s = { 0.12f, 0.58f, 0.98f, 0.94f, 0.58f, 0.12f };
                string c = rng.NextDouble() < 0.5 ? bag : bag2;
                var rings = new List<Vector3[]>();
                for (int i = 0; i < t.Length; i++)
                {
                    var r = Ring(V(t[i] * len, 0, 0), Vector3.forward, Vector3.up, 0.26f * w[i], 0.17f * s[i], 8, 2.7f);
                    for (int j = 0; j < r.Length; j++) { if (r[j].y < -0.11f) r[j].y = -0.11f; r[j] = at + q * (r[j] + V(0, 0.11f, 0)); }
                    rings.Add(r);
                }
                Loft(c, rings, 55f);
            }
            // Sandbag wall along an arc around `at`, angles in degrees (0 = +x, 90 = +z).
            void BagArc(Vector3 at, float radius, float from, float to, int layers)
            {
                float len = radius * Mathf.Abs(to - from) * Mathf.Deg2Rad;
                for (int l = 0; l < layers; l++)
                {
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.74f) - l);
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.Lerp(from, to, (i + 0.5f + l * 0.5f) / (n + l));
                        var p = at + V(Mathf.Cos(a * Mathf.Deg2Rad) * radius, l * 0.26f, Mathf.Sin(a * Mathf.Deg2Rad) * radius);
                        Bag(p, -a - 90f);
                    }
                }
            }
            // Ammunition crate with soft edges, a lid, two straps and rope handles.
            void Crate(Vector3 at, float yaw, Vector3 size, string body, string lid)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                float h = size.y;
                SoftBox(body, at, V(size.x, h * 0.78f, size.z), q, 0.06f, 7f, 0f, 12, true);
                SoftBox(lid, at + q * V(0, h * 0.76f, 0), V(size.x * 1.05f, h * 0.2f, size.z * 1.07f), q, 0.06f, 7f, h * 0.07f, 12, true);
                foreach (var x in new[] { -0.3f, 0.3f })
                    SoftBox(steel, at + q * V(x * size.x, 0.02f, 0), V(0.09f, h * 0.96f, size.z * 1.09f), q, 0.03f, 8f, h * 0.06f, 8, true);
                foreach (var s in new[] { -1f, 1f })
                {
                    float x = s * size.x * 0.5f;
                    Tube(rope, Bez(at + q * V(x, h * 0.56f, -size.z * 0.2f), at + q * V(x + s * 0.2f, h * 0.22f, 0), at + q * V(x, h * 0.56f, size.z * 0.2f), 4), 0.032f, 0.032f, 4);
                }
            }
            // Aircraft wheel lying or leaning.
            void Wheel(Vector3 at, Quaternion q)
            {
                Torus(rubber, at, q, 0.34f, 0.17f, 12, 8);
                Lathe(belly, at, q, 10, 40f, 0f, -0.1f, 0.18f, -0.09f, 0.2f, -0.05f, 0.2f, 0.05f, 0.18f, 0.09f, 0.1f, 0.1f, 0.08f, 0.15f, 0f, 0.16f);
            }
            // One propeller blade from the hub along `dir` in the plane facing `axis`.
            void Blade(Vector3 hub, Vector3 axis, Vector3 dir, float len, string col, string tip)
            {
                axis.Normalize(); dir = Vector3.ProjectOnPlane(dir, axis).normalized;
                var across = Vector3.Cross(axis, dir);
                float[] t = { 0.08f, 0.2f, 0.45f, 0.72f, 0.84f, 0.94f, 1f };
                float[] w = { 0.06f, 0.11f, 0.165f, 0.15f, 0.135f, 0.095f, 0.02f };
                var rings = new List<Vector3[]>();
                for (int i = 0; i < t.Length; i++)
                {
                    float twist = Mathf.Lerp(48f, 12f, t[i]) * Mathf.Deg2Rad;
                    var u = across * Mathf.Cos(twist) + axis * Mathf.Sin(twist);
                    var n = Vector3.Cross(dir, u).normalized;
                    rings.Add(Ring(hub + dir * (t[i] * len), u, n, w[i], Mathf.Lerp(0.045f, 0.01f, t[i]), 6, 2f));
                }
                Loft(col, rings, 55f, true, true, p => Vector3.Dot(p - hub, dir) > len * 0.82f ? tip : col);
            }
            // Airfoil cross section: leading edge at `lead`, chord along `back`, thickness along `up`.
            Vector3[] Foil(Vector3 lead, Vector3 back, Vector3 up, float chord, float thick)
            {
                float[] x = { 0f, 0.03f, 0.1f, 0.22f, 0.38f, 0.56f, 0.76f, 0.9f, 1f };
                float Y(float s) => 5f * thick * (0.2969f * Mathf.Sqrt(s) - 0.126f * s - 0.3516f * s * s + 0.2843f * s * s * s - 0.1015f * s * s * s * s);
                var o = new List<Vector3>();
                for (int i = 0; i < x.Length; i++) o.Add(lead + back * (x[i] * chord) + up * (Y(x[i]) * chord));
                for (int i = x.Length - 2; i > 0; i--) o.Add(lead + back * (x[i] * chord) - up * (Y(x[i]) * chord * 0.7f));
                return o.ToArray();
            }
            float Round(float s, float from) => s <= from ? 1f : Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow((s - from) / (1f - from), 2f)));

            // ---------- arched hangar (barracks slot): the approved barracks arch, grown into corrugated metal ----------
            void Hangar()
            {
                const float W = 2.8f, H = 3.05f, Z0 = -2.9f, Z1 = 3.35f, DW = 1.9f, DH = 2.3f;
                Vector3[] Arch(float z, float w, float h, int n = 16, float pow = 0.78f)
                {
                    var r = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++) { float a = i / (float)n * Mathf.PI; r[i] = V(Mathf.Cos(a) * w, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), pow) * h, z); }
                    return r;
                }
                var rings = new List<Vector3[]>();
                int count = 26;
                for (int i = 0; i <= count; i++)
                {
                    float z = Mathf.Lerp(Z0, Z1, i / (float)count), k = i % 2 == 0 ? 1f : 0.962f;
                    rings.Add(Arch(z, W * k, H * k));
                }
                Loft(metal, rings, 28f, false, false, p =>
                {
                    float a = Mathf.Atan2(p.y, p.x / W * H) * Mathf.Rad2Deg;
                    if (p.z > -1.15f && p.z < 0.1f && a > 95f && a < 150f) return patch;
                    if (p.z > 1.6f && p.z < 2.55f && a > 25f && a < 66f) return ochre;
                    return p.z > -0.85f && p.z < 1.3f ? metal2 : metal;
                });
                // arched ribs, the same rhythm as the barracks frame
                foreach (var z in new[] { Z0, -0.85f, 1.3f, Z1 })
                {
                    float edge = z == Z0 || z == Z1 ? 0.13f : 0.085f;
                    Tube(frame, Arch(z, W * 1.02f, H * 1.02f, 16), edge, edge, 6);
                }
                // front wall around the doorway
                surf++;
                var outer = Arch(Z0, W * 0.99f, H * 0.99f, 18); var hole = Arch(Z0, DW, DH, 18, 0.55f);
                for (int i = 0; i < 18; i++)
                {
                    Tri(metal2, outer[i], outer[i + 1], hole[i + 1], Vector3.back, 0f); Tri(metal2, outer[i], hole[i + 1], hole[i], Vector3.back, 0f);
                }
                Tube(frame, Arch(Z0 - 0.02f, DW, DH, 18, 0.55f), 0.09f, 0.09f, 6);
                // dark inside and the back wall
                Loft(inner, new List<Vector3[]> { Arch(Z0, DW, DH, 18, 0.55f), Arch(Z0 + 1.15f, DW * 0.97f, DH * 0.98f, 18, 0.55f) }, 0f, false, true, null, true);
                surf++;
                var back = Arch(Z1, W * 0.99f, H * 0.99f, 18);
                for (int i = 0; i < 18; i++) Tri(patch, V(0, 0, Z1), back[i], back[i + 1], Vector3.forward, 0f);
                // two sliding door leaves, pushed aside, their tops following the arch
                foreach (var s in new[] { -1f, 1f })
                {
                    var leaf = new List<Vector3[]>();
                    for (int i = 0; i <= 8; i++)
                    {
                        float x = Mathf.Lerp(1.22f, 2.18f, i / 8f);
                        float top = Mathf.Pow(Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(x / (W * 0.96f), 2f))), 0.78f) * H * 0.9f;
                        float z = Z0 - 0.2f;
                        leaf.Add(new[] { V(s * x, 0.05f, z), V(s * x, top, z), V(s * x, top, z + 0.07f), V(s * x, 0.05f, z + 0.07f) });
                    }
                    Loft(metal, leaf, 0f, true, true, p => (int)(Mathf.Abs(p.x) / 0.12f) % 2 == 0 ? metal : patch);
                    Tube(frame, leaf.ConvertAll(r => (r[1] + r[2]) * 0.5f).ToArray(), 0.06f, 0.06f, 6);
                }
                // aircraft nose and propeller looking out of the door
                var hub = V(0f, 1.2f, -4.05f);
                var along = Quaternion.Euler(-90f, 0f, 0f); // lathe axis towards -z
                Lathe(olive, V(0, 1.2f, -2.1f), along, 14, 40f, 0.5f, 0f, 0.66f, 0.45f, 0.74f, 0.95f, 0.76f, 1.35f);
                Lathe(cream, V(0, 1.2f, -2.1f), along, 14, 40f, 0.76f, 1.35f, 0.75f, 1.52f, 0.70f, 1.64f, 0.63f, 1.70f);
                Lathe(inner, V(0, 1.2f, -2.1f), along, 14, 40f, 0.63f, 1.70f, 0.55f, 1.62f, 0f, 1.62f);
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f;
                    var d = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                    Tube(steel, new[] { V(0, 1.2f, -3.76f) + d * 0.2f, V(0, 1.2f, -3.76f) + d * 0.52f }, 0.09f, 0.07f, 6);
                }
                for (int i = 0; i < 3; i++)
                {
                    float a = (90f + 18f + i * 120f) * Mathf.Deg2Rad;
                    Blade(hub, Vector3.back, V(Mathf.Cos(a), Mathf.Sin(a), 0), 1.18f, steel, ochre);
                }
                Lathe(cream, V(0, 1.2f, -3.72f), along, 12, 50f, 0.24f, 0f, 0.23f, 0.34f, 0.15f, 0.5f, 0f, 0.58f);
                foreach (var s in new[] { -1f, 1f })
                {
                    Tube(steel, Bez(V(s * 0.4f, 0.8f, -3.0f), V(s * 0.9f, 0.75f, -3.35f), V(s * 0.95f, 0.34f, -3.45f), 6), 0.08f, 0.06f, 6);
                    var q = Quaternion.Euler(0, 0, 90f);
                    Torus(rubber, V(s * 1.05f, 0.34f, -3.45f), q, 0.21f, 0.12f, 12, 8);
                    Lathe(belly, V(s * 1.05f, 0.34f, -3.45f), q, 10, 40f, 0f, -0.08f, 0.12f, -0.07f, 0.12f, 0.07f, 0f, 0.09f);
                }
                // concrete apron, footings, vents, barrels by the door
                SoftBox(concrete, V(0, -0.03f, -4.15f), V(5.7f, 0.09f, 2.6f), Quaternion.identity, 0.03f, 14f, 0f, 28);
                foreach (var x in new[] { -0.95f, 0.95f }) Tube(patch, new[] { V(x, 0.052f, -5.4f), V(x, 0.052f, -2.9f) }, 0.022f, 0.022f, 4);
                foreach (var s in new[] { -1f, 1f }) Tube(concrete, new[] { V(s * W, 0.06f, Z0), V(s * W, 0.06f, Z1) }, 0.17f, 0.17f, 6);
                foreach (var z in new[] { -1.9f, 0.25f, 2.35f })
                    Lathe(steel, V(0, H * 0.95f, z), Quaternion.identity, 8, 40f, 0.2f, 0f, 0.17f, 0.28f, 0.34f, 0.3f, 0.26f, 0.43f, 0f, 0.5f);
                Barrel(V(-2.42f, 0.05f, -3.75f), Quaternion.identity, olive, ochre);
                Barrel(V(-2.05f, 0.05f, -4.55f), Quaternion.Euler(0, 40, 0), patch, cream);
            }

            // ---------- windsock on a guyed mast (tower slot) ----------
            void Windsock()
            {
                Lathe(concrete, Vector3.zero, Quaternion.identity, 16, 35f, 1.75f, -0.02f, 1.72f, 0.1f, 1.6f, 0.14f, 0f, 0.14f);
                Lathe(steel, V(0, 0.12f, 0), Quaternion.identity, 10, 40f, 0.38f, 0f, 0.34f, 0.2f, 0.2f, 0.32f);
                var mast = new Vector3[9];
                for (int i = 0; i < mast.Length; i++) mast[i] = V(0, Mathf.Lerp(0.2f, 6.6f, i / 8f), 0);
                for (int i = 0; i < 8; i++) Tube(i % 2 == 0 ? cream : frame, new[] { mast[i], mast[i + 1] }, Mathf.Lerp(0.16f, 0.085f, i / 8f), Mathf.Lerp(0.16f, 0.085f, (i + 1) / 8f), 8, false);
                for (int i = 0; i < 3; i++)
                {
                    float a = (i * 120f + 40f) * Mathf.Deg2Rad;
                    var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    Tube(steel, Bez(d * 1.3f + V(0, 0.12f, 0), d * 0.7f + V(0, 1.0f, 0), V(0, 2.9f, 0) + d * 0.1f, 8), 0.09f, 0.05f, 6);
                    Tube(rope, Bez(V(0, 5.5f, 0), d * 1.25f + V(0, 2.5f, 0), d * 2.2f + V(0, 0.08f, 0), 8), 0.025f, 0.025f, 4);
                    Lathe(steel, d * 2.2f, Quaternion.identity, 8, 40f, 0.14f, -0.02f, 0.08f, 0.16f, 0f, 0.18f);
                }
                Torus(steel, V(0, 1.45f, 0), Quaternion.identity, 0.55f, 0.035f, 16, 6);
                Lathe(steel, V(0, 6.55f, 0), Quaternion.identity, 10, 40f, 0.13f, 0f, 0.15f, 0.09f, 0.08f, 0.14f, 0.07f, 0.3f, 0f, 0.36f);
                // the sock: striped cloth cone, drooping, open at the mouth
                var dir = (Quaternion.Euler(0, 28f, 0) * V(1, 0, -0.35f)).normalized;
                var start = V(0, 6.62f, 0) + dir * 0.45f;
                Vector3 Spine(float t) => start + dir * (2.75f * t) + V(0, -1.05f * t * t + 0.07f * Mathf.Sin(t * 8f) * t, 0);
                var outerRings = new List<Vector3[]>();
                const int n = 20;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    var d = (Spine(Mathf.Min(1f, t + 0.02f)) - Spine(Mathf.Max(0f, t - 0.02f))).normalized;
                    var u = Vector3.Cross(Vector3.up, d).normalized; var v = Vector3.Cross(d, u);
                    float r = Mathf.Lerp(0.58f, 0.2f, t) * (1f + 0.07f * Mathf.Sin(t * 31f));
                    outerRings.Add(Ring(Spine(t), u, v, r, r * (1f - 0.12f * t), 12));
                }
                for (int k = 0; k < 5; k++) Loft(k % 2 == 0 ? ochre : cream, outerRings.GetRange(k * 4, 5), 55f, false, false);
                Loft(inner, outerRings.GetRange(0, 7), 55f, false, true, null, true);
                var mouth = new List<Vector3>(outerRings[0]) { outerRings[0][0] };
                Tube(steel, mouth.ToArray(), 0.045f, 0.045f, 5, false);
                foreach (var i in new[] { 0, 4, 7, 11 }) Tube(rope, new[] { V(0, 6.65f, 0), outerRings[0][i] }, 0.018f, 0.018f, 4);
                // base clutter that fills the footprint
                BagArc(V(0, 0.1f, 0), 1.5f, 55f, 205f, 2);
                Barrel(V(0.95f, 0.12f, -0.45f), Quaternion.identity, olive, cream);
                Barrel(V(0.45f, 0.12f, -1.12f), Quaternion.Euler(0, 70, 0), patch, ochre);
                int m = Mark(); Crate(Vector3.zero, 0f, V(1.0f, 0.55f, 0.62f), wood, wood2); Move(m, Matrix4x4.TRS(V(-0.85f, 0.13f, -0.85f), Quaternion.Euler(0, -34, 0), Vector3.one));
            }

            // ---------- fuel barrels ----------
            void SingleBarrel() => Barrel(Vector3.zero, Quaternion.identity, olive, ochre);
            void BarrelGroup()
            {
                Barrel(V(-0.45f, 0, 0.15f), Quaternion.identity, olive, cream);
                Barrel(V(0.42f, 0, 0.35f), Quaternion.Euler(0, 120, 0), patch, ochre);
                int m = Mark(); Barrel(V(0, -0.58f, 0), Quaternion.identity, patch, olive2);
                Pose(m, Quaternion.Euler(0, 24, 90), V(0.15f, 0, -0.6f));
            }
            void BarrelStack()
            {
                void Lying(float x, float y, float yaw, string body, string band)
                {
                    int m = Mark(); Barrel(V(0, -0.58f, 0), Quaternion.identity, body, band);
                    Move(m, Matrix4x4.TRS(V(x, y, 0), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0), Vector3.one));
                }
                Lying(-0.45f, 0.43f, 2f, olive, cream); Lying(0.45f, 0.43f, -3f, patch, ochre); Lying(0.01f, 1.19f, 1f, olive, ochre);
                foreach (var s in new[] { -1f, 1f })
                    foreach (var z in new[] { -0.35f, 0.35f })
                        Lathe(wood, V(s * 0.93f, -0.02f, z), Quaternion.identity, 10, 40f, 0.18f, 0f, 0.12f, 0.2f, 0f, 0.23f);
            }
            // ---------- sandbag arc ----------
            void SandbagArc() => BagArc(V(0, 0, -0.7f), 1.35f, 25f, 155f, 3);
            // ---------- crates ----------
            void CrateStack()
            {
                Crate(V(-0.32f, 0, 0.1f), 8f, V(1.35f, 0.58f, 0.72f), wood, wood2);
                Crate(V(-0.28f, 0.6f, 0.12f), -16f, V(1.05f, 0.48f, 0.6f), olive, olive2);
                Crate(V(0.78f, 0, -0.38f), 74f, V(0.85f, 0.46f, 0.55f), wood2, wood);
            }
            // ---------- stores under a tarpaulin ----------
            void Tarp()
            {
                const int nx = 18, nz = 14;
                float Lump(float x, float z, float cx, float cz, float rx, float rz, float h)
                {
                    float d = Mathf.Pow(Mathf.Pow(Mathf.Abs((x - cx) / rx), 6f) + Mathf.Pow(Mathf.Abs((z - cz) / rz), 6f), 1f / 6f);
                    float edge = Mathf.Clamp01((1.22f - d) / 0.3f);
                    return h * edge * (1f - 0.08f * Mathf.Clamp01(1f - d));
                }
                Vector3 At(float u, float v)
                {
                    float k = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                    float len = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
                    float s = len > 1e-4f ? k / len : 1f;
                    float turn = Mathf.Atan2(v, u);
                    float hem = 1f + 0.09f * Mathf.Sin(turn * 7f + 1f) * Mathf.Clamp01(k * 3f - 2f);
                    float x = u * s * 1.4f * hem, z = v * s * 1.02f * hem;
                    float h = Mathf.Max(Lump(x, z, -0.45f, 0.08f, 0.6f, 0.55f, 1.05f), Lump(x, z, 0.5f, -0.1f, 0.55f, 0.5f, 0.66f));
                    h = Mathf.Max(h, Lump(x, z, 0.02f, 0.02f, 1.02f, 0.62f, 0.3f));
                    h += 0.075f * Mathf.Sin(turn * 13f) * Mathf.Clamp01(k * 2.6f - 1.5f) * Mathf.Clamp01((0.7f - h) * 3f);
                    h += 0.025f * Mathf.Sin(x * 7f + z * 4f) * Mathf.Clamp01(1.6f - k * 1.6f);
                    if (k > 0.97f) h = 0.015f;
                    return V(x, Mathf.Max(0.015f, h), z);
                }
                surf++;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        float u0 = i / (float)nx * 2f - 1f, u1 = (i + 1) / (float)nx * 2f - 1f, v0 = j / (float)nz * 2f - 1f, v1 = (j + 1) / (float)nz * 2f - 1f;
                        Vector3 a = At(u0, v0), b = At(u1, v0), c = At(u1, v1), d = At(u0, v1);
                        string col = Mathf.Max(Mathf.Abs(u0 + u1), Mathf.Abs(v0 + v1)) > 1.65f ? cloth2 : cloth;
                        Tri(col, a, b, c, Vector3.up, 38f); Tri(col, a, c, d, Vector3.up, 38f);
                    }
                void Lash(System.Func<float, Vector3> run)
                {
                    var path = new List<Vector3>();
                    for (int i = 0; i <= 12; i++) path.Add(run(i / 6f - 1f) + V(0, 0.045f, 0));
                    Tube(rope, path.ToArray(), 0.032f, 0.032f, 4);
                    foreach (var end in new[] { path[0], path[path.Count - 1] })
                    {
                        var outward = V(end.x, 0, end.z).normalized * 0.13f;
                        Tube(rope, new[] { end, end + outward + V(0, -0.02f, 0) }, 0.03f, 0.03f, 4);
                        Tube(wood, new[] { end + outward + V(0, -0.05f, 0), end + outward * 1.5f + V(0, 0.2f, 0) }, 0.065f, 0.035f, 5);
                    }
                }
                Lash(v => At(-0.4f, v)); Lash(v => At(0.34f, v)); Lash(u => At(u, 0.08f));
                Crate(V(1.2f, 0, -0.78f), 34f, V(0.78f, 0.42f, 0.5f), wood, wood2);
            }
            // ---------- spare wheels ----------
            void Wheels()
            {
                Wheel(V(-0.15f, 0.17f, 0.1f), Quaternion.identity);
                Wheel(V(-0.08f, 0.5f, 0.14f), Quaternion.Euler(3, 30, -4));
                Wheel(V(0.72f, 0.46f, -0.15f), Quaternion.Euler(0, 20, 62));
            }
            // ---------- propeller leaning on a crate ----------
            void Propeller()
            {
                Crate(V(0, 0, 0.35f), 0f, V(1.15f, 0.6f, 0.7f), wood, wood2);
                var hub = V(0.05f, 0.82f, -0.2f);
                var axis = (Quaternion.Euler(24f, 0f, 0f) * Vector3.back).normalized;
                foreach (var a in new[] { 90f, 210f, 330f })
                    Blade(hub, axis, Quaternion.AngleAxis(a - 90f, axis) * Vector3.up, a == 90f ? 1.25f : 0.95f, steel, ochre);
                Lathe(cream, hub - axis * 0.08f, Quaternion.FromToRotation(Vector3.up, axis), 16, 50f, 0f, -0.02f, 0.21f, 0f, 0.2f, 0.2f, 0.13f, 0.34f, 0f, 0.42f);
            }
            // ---------- tail section of a wrecked plane ----------
            void Tail()
            {
                const float L = 3.1f;
                float Rad(float z) => Mathf.Lerp(0.66f, 0.1f, Mathf.Pow(z / L, 1.35f));
                float Axis(float z) => 0.66f + 0.34f * Mathf.Pow(z / L, 1.6f);
                string Skin(Vector3 p)
                {
                    if (p.y < Axis(Mathf.Clamp(p.z, 0, L)) - Rad(Mathf.Clamp(p.z, 0, L)) * 0.28f) return belly;
                    return p.z > 1.4f && p.z < 1.72f ? cream : olive;
                }
                var rings = new List<Vector3[]>();
                for (int i = 0; i <= 16; i++)
                {
                    float z = i / 16f * L;
                    var r = Ring(V(0, Axis(z), z), Vector3.right, Vector3.up, Rad(z) * 0.86f, Rad(z), 16);
                    if (i == 0) for (int j = 0; j < r.Length; j++) r[j].z += (j % 2 == 0 ? -0.13f : 0.04f) + R(-0.1f, 0.08f);
                    rings.Add(r);
                }
                Loft(olive, rings, 50f, false, true, Skin);
                // torn open end: dark inside with two frames
                var hole = new List<Vector3[]> { rings[0], Ring(V(0, Axis(0.8f), 0.8f), Vector3.right, Vector3.up, Rad(0.8f) * 0.78f, Rad(0.8f) * 0.9f, 16) };
                Loft(inner, hole, 50f, false, true, null, true);
                foreach (var z in new[] { 0.22f, 0.5f })
                {
                    var f = new List<Vector3>(Ring(V(0, Axis(z), z), Vector3.right, Vector3.up, Rad(z) * 0.78f, Rad(z) * 0.9f, 14)); f.Add(f[0]);
                    Tube(steel, f.ToArray(), 0.035f, 0.035f, 4, false);
                }
                // fin with a rounded tip and two painted bands
                var fin = new List<Vector3[]>();
                for (int i = 0; i <= 12; i++)
                {
                    float s = i / 12f, y = Mathf.Lerp(0.9f, 2.55f, s), chord = Mathf.Lerp(1.3f, 0.78f, s) * Round(s, 0.68f);
                    float centre = Mathf.Lerp(2.38f, 2.86f, s);
                    fin.Add(Foil(V(0, y, centre - chord * 0.5f), Vector3.forward, Vector3.right, chord, 0.13f));
                }
                Loft(olive, fin, 50f, true, true, p => p.y > 1.78f && p.y < 1.99f ? cream : p.y > 1.99f && p.y < 2.14f ? ochre : olive);
                // tailplanes
                foreach (var side in new[] { -1f, 1f })
                {
                    var plane = new List<Vector3[]>();
                    for (int i = 0; i <= 10; i++)
                    {
                        float s = i / 10f, chord = Mathf.Lerp(0.95f, 0.55f, s) * Round(s, 0.65f), centre = Mathf.Lerp(2.45f, 2.75f, s);
                        plane.Add(Foil(V(side * Mathf.Lerp(0.1f, 1.55f, s), 0.93f, centre - chord * 0.5f), Vector3.forward, Vector3.up, chord, 0.11f));
                    }
                    Loft(olive, plane, 50f, true, true, p => Mathf.Abs(p.x) > 1.22f ? ochre : olive);
                }
            }
            void TailWreck()
            {
                int m = Mark(); Tail();
                Pose(m, Quaternion.Euler(0, 0, 9f), V(0, 0, -1.4f), 0.07f);
                for (int i = 0; i < 3; i++) Bag(V(-0.78f + i * 0.05f, 0, -1.0f + i * 0.72f), 88f + i * 9f, 0.76f);
            }
            // ---------- a wing resting on a crate ----------
            void Wing()
            {
                const float L = 3.7f;
                float Chord(float s) => Mathf.Lerp(1.45f, 0.92f, s) * Round(s, 0.76f);
                float Centre(float s) => 0.12f * s;
                string Skin(Vector3 p) => p.x > L * 0.82f ? ochre : p.z < Centre(p.x / L) - Chord(Mathf.Clamp01(p.x / L)) * 0.3f ? olive2 : olive;
                var rings = new List<Vector3[]>();
                for (int i = 0; i <= 16; i++)
                {
                    float s = i / 16f, c = Chord(s);
                    var r = Foil(V(s * L, 0, Centre(s) - c * 0.5f), Vector3.forward, Vector3.up, c, 0.15f);
                    if (i == 0) for (int j = 0; j < r.Length; j++) r[j].x += (j % 2 == 0 ? -0.12f : 0.03f) + R(-0.08f, 0.07f);
                    rings.Add(r);
                }
                Loft(olive, rings, 50f, false, true, Skin);
                // torn root: dark rib and bent spars
                var rib = Foil(V(0.14f, 0, Centre(0) - Chord(0) * 0.47f), Vector3.forward, Vector3.up, Chord(0) * 0.93f, 0.13f);
                Loft(inner, new List<Vector3[]> { rings[0], rib }, 0f, false, true, null, true);
                Tube(steel, Bez(V(0.15f, 0.03f, -0.25f), V(-0.25f, 0.05f, -0.28f), V(-0.45f, 0.2f, -0.4f)), 0.035f, 0.025f);
                Tube(steel, Bez(V(0.15f, 0.0f, 0.25f), V(-0.3f, 0.0f, 0.22f), V(-0.4f, -0.1f, 0.3f)), 0.035f, 0.025f);
                // aileron behind the trailing edge, drooping
                var flap = new List<Vector3[]>();
                for (int i = 0; i <= 10; i++)
                {
                    float s = Mathf.Lerp(0.42f, 0.84f, i / 10f);
                    var lead = V(s * L, -0.01f, Centre(s) + Chord(s) * 0.5f + 0.025f);
                    flap.Add(Foil(lead, Quaternion.Euler(16f, 0, 0) * Vector3.forward, Quaternion.Euler(16f, 0, 0) * Vector3.up, 0.3f * Mathf.Sin(Mathf.Lerp(0.6f, 2.5f, i / 10f)), 0.17f));
                }
                Loft(olive2, flap, 50f);
                // round marking lying on the upper skin
                float Top(float x, float z)
                {
                    float s = x / L, c = Chord(s), u = Mathf.Clamp01((z - Centre(s)) / c + 0.5f);
                    return 5f * 0.15f * (0.2969f * Mathf.Sqrt(u) - 0.126f * u - 0.3516f * u * u + 0.2843f * u * u * u - 0.1015f * u * u * u * u) * c;
                }
                void Disc(string col, float r0, float r1, float lift)
                {
                    surf++;
                    for (int k = 0; k < 2; k++)
                        for (int j = 0; j < 18; j++)
                        {
                            Vector3 P(float r, int a) { float x = 2.45f + Mathf.Cos(a / 18f * Mathf.PI * 2f) * r, z = Centre(2.45f / L) + Mathf.Sin(a / 18f * Mathf.PI * 2f) * r; return V(x, Top(x, z) + lift, z); }
                            float a0 = Mathf.Lerp(r0, r1, k / 2f), a1 = Mathf.Lerp(r0, r1, (k + 1) / 2f);
                            Tri(col, P(a0, j), P(a1, j), P(a1, j + 1), Vector3.up, 50f); Tri(col, P(a0, j), P(a1, j + 1), P(a0, j + 1), Vector3.up, 50f);
                        }
                }
                Disc(cream, 0.25f, 0.44f, 0.016f); Disc(ochre, 0f, 0.15f, 0.018f);
            }
            void WingWreck()
            {
                int m = Mark(); Wing();
                Pose(m, Quaternion.Euler(-9f, 0, -13f), V(-1.75f, 0, 0), 0.04f);
                // the crate is as high as the underside of the wing above it
                float under = float.MaxValue;
                for (int i = m; i < tris.Count; i++)
                    foreach (var p in new[] { tris[i].a, tris[i].b, tris[i].c })
                        if (p.x > -1.6f && p.x < -1.1f && p.z > -0.35f && p.z < 0.45f) under = Mathf.Min(under, p.y);
                Crate(V(-1.35f, 0, 0.05f), 78f, V(0.95f, Mathf.Clamp(under, 0.3f, 0.9f), 0.6f), wood, wood2);
            }
            // ---------- dry grass and stones ----------
            void Tuft()
            {
                string[] tones = { "#7C6D3C", "#8E7E4A", "#5C5229" };
                for (int i = 0; i < 40; i++)
                {
                    float a = R(0, 6.283f), d = Mathf.Sqrt(R(0, 1)) * 0.55f;
                    var foot = V(Mathf.Cos(a) * d, -0.03f, Mathf.Sin(a) * d);
                    var lean = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * R(0.15f, 0.42f) * (0.4f + d);
                    float h = R(0.3f, 0.68f) * (1.1f - d * 0.7f);
                    var side = Vector3.Cross(lean.normalized, Vector3.up) * 0.075f;
                    Vector3 p1 = foot + lean * 0.35f + V(0, h * 0.7f, 0), p2 = foot + lean + V(0, h, 0);
                    string c = tones[rng.Next(3)];
                    surf++;
                    foreach (var n in new[] { lean + V(0, 0.4f, 0), -lean - V(0, 0.4f, 0) })
                    {
                        // normal override (smooth < 0): both faces take the light of level ground, no black or glaring blades
                        Tri(c, foot - side, foot + side, p1 + side * 0.6f, n, -1f); Tri(c, foot - side, p1 + side * 0.6f, p1 - side * 0.6f, n, -1f);
                        Tri(c, p1 - side * 0.6f, p1 + side * 0.6f, p2, n, -1f);
                    }
                }
            }
            void Stone(Vector3 at, float rx, float ry, float rz, string col)
            {
                var rings = new List<Vector3[]>();
                float seed = R(0, 20);
                for (int i = 0; i <= 6; i++)
                {
                    float y = Mathf.Sin(Mathf.Lerp(-0.4f, 1.35f, i / 6f)), k = Mathf.Sqrt(Mathf.Max(0.02f, 1f - y * y));
                    var r = new Vector3[12];
                    for (int j = 0; j < r.Length; j++)
                    {
                        float a = j / 12f * Mathf.PI * 2f;
                        var d = V(Mathf.Cos(a) * k, y, Mathf.Sin(a) * k);
                        float n = Mathf.PerlinNoise(seed + d.x * 1.4f + d.y * 0.9f, seed + d.z * 1.4f - d.y * 0.7f) - 0.5f;
                        r[j] = at + Vector3.Scale(d * (1f + n * 0.5f), V(rx, ry, rz));
                    }
                    rings.Add(r);
                }
                Loft(col, rings, 30f);
            }
            void Stones()
            {
                Stone(V(0, 0.1f, 0), 0.75f, 0.55f, 0.6f, "#665D49");
                Stone(V(0.8f, 0.05f, -0.3f), 0.42f, 0.3f, 0.36f, "#59513F");
                Stone(V(-0.55f, 0.02f, -0.55f), 0.25f, 0.2f, 0.28f, "#716853");
            }
        }
    }
}
