using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Winged Hussar: dark wine coat with steel plates, a round steel helmet and two feathered wings on the back.
    /// The commander's wings are 1.4 times as large and carry a banner between them.
    /// </summary>
    public static partial class SkinSetup
    {
        [MenuItem("Recruit Rush/Shop/Skins/Build Winged Hussar")]
        public static void BuildWinged()
        {
            var def = StartBuild("Skin_Winged");
            if (!def) return;
            var parts = Parts();
            var texture = WingedAtlas(parts.body, Textures + "/T_Skin_Winged.png");
            var material = SkinMaterial(Materials + "/M_Skin_Winged.mat", texture);

            def.material = material;
            def.soldier = new SkinDef.Look
            {
                head = Save(Helmet(parts.head, false), "Winged_Soldier_Head"),
                back = Save(SoldierWings(), "Winged_Soldier_Back")
            };
            def.commander = new SkinDef.Look
            {
                head = Save(Helmet(parts.head, true), "Winged_Commander_Head"),
                back = Save(CommanderWings(), "Winged_Commander_Back")
            };
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Debug.Log("[SHOP] Winged Hussar built.");
        }

        // Rectangles of the new geometry's colours in the Winged atlas (256-px units from the top left).
        static readonly RectInt WSteel = new(200, 164, 52, 34);
        static readonly RectInt WIron = new(200, 202, 12, 12);
        static readonly RectInt WBrass = new(214, 202, 12, 12);
        static readonly RectInt WFeather = new(228, 202, 24, 12);
        static readonly RectInt WTip = new(200, 216, 12, 12);
        static readonly RectInt WWine = new(214, 216, 12, 12);
        static readonly RectInt WCream = new(228, 216, 24, 12);
        static readonly RectInt WWood = new(200, 230, 12, 12);

        static readonly Color32 Wine = Hex(0x4E2433), Steel = Hex(0x858F9B), Iron = Hex(0x474E58);

        static Texture2D WingedAtlas(Mesh body, string path)
        {
            var px = LoadAtlas();
            Repaint(px, new RectInt(0, 81, 81, 84), (c, x, y) =>
            {
                if (IsSkin(c)) return c;
                if (x >= 72 && c.r >= 135) return Hex(0x8D7743);
                if (x < 37 || c.r >= 135) return Wine;
                return Shade(Wine, Mathf.Min(1.2f, Lum(c) / 81f));
            });
            Repaint(px, new RectInt(81, 94, 14, 13), (c, x, y) => IsSkin(c) ? c : Shade(Wine, 1.08f)); // sleeves
            Repaint(px, new RectInt(81, 107, 14, 13), (c, x, y) => Hex(0x2A151D));
            Repaint(px, new RectInt(81, 120, 14, 13), (c, x, y) => Hex(0x1A1216));
            Repaint(px, new RectInt(81, 133, 14, 15), (c, x, y) => Shade(Iron, Lum(c) / 105f)); // greaves
            Repaint(px, new RectInt(95, 81, 29, 27), (c, x, y) => c.r < 90 ? c : Shade(Wine, c.r >= 170 ? 1.35f : 1.12f));
            Repaint(px, new RectInt(95, 108, 29, 18), (c, x, y) => c.r < 90 ? c : Shade(Hex(0x1E161A), Lum(c) / 125f));

            // Breastplate with the seams of its lames, and a belt.
            PaintTorso(px, body, false, Steel, (at, _) =>
            {
                float half = Mathf.Lerp(0.17f, 0.25f, Mathf.InverseLerp(0.62f, 0.94f, at.z));
                float plate = Mathf.Min(half - Mathf.Abs(at.x), Mathf.Min(at.z - 0.615f, 0.945f - at.z));
                return plate;
            });
            PaintTorso(px, body, false, Iron, (at, _) =>
            {
                float seam = Mathf.Min(Mathf.Abs(at.z - 0.70f), Mathf.Abs(at.z - 0.79f));
                return Mathf.Max(Mathf.Min(0.011f - seam, 0.2f - Mathf.Abs(at.x)), 0.028f - Mathf.Abs(at.z - 0.565f));
            });
            // A brass-buckled belt behind.
            PaintTorso(px, body, true, Hex(0x8D7743), (at, panel) => panel ? 0.026f - Mathf.Abs(at.z - 0.55f) : -1f);

            // Colours of the new meshes. The steel is banded light to dark, so the dome shines without a metal shader.
            Fill(px, new RectInt(196, 160, 60, 96), Hex(0x2A151D));
            Fill(px, WSteel, (u, v, x, y) =>
            {
                var c = Color.Lerp(Hex(0x3F4651), Hex(0x939EAA), Mathf.SmoothStep(0f, 1f, 1f - v));
                float shine = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI * 6f)), 6f);
                return Color.Lerp(c, Hex(0xC4CDD6), shine * 0.5f * (1f - v * 0.6f));
            });
            Fill(px, WIron, Iron);
            Fill(px, WBrass, Hex(0x8D7743));
            Fill(px, WFeather, Hex(0xCFC4AE));
            Fill(px, WTip, Hex(0x3A2A2B));
            Fill(px, WWine, Hex(0x6A2F45));
            Fill(px, WCream, Hex(0xE6DCC0));
            Fill(px, WWood, Hex(0x4A2F27));
            return SaveAtlas(px, path);
        }

        /// <summary>Face plus the round steel helmet. Head space: z up, -y front.</summary>
        static Mesh Helmet(Mesh pack, bool commander)
        {
            var shape = Face(pack);
            float[,] levels =
            {
                { 0.268f, 0.305f, 0.021f, 0.096f, -0.090f },
                { 0.368f, 0.404f, 0.022f, 0.108f, -0.085f }, // flared rim
                { 0.348f, 0.380f, 0.026f, 0.165f, 0.000f },
                { 0.350f, 0.382f, 0.032f, 0.285f, 0.200f },
                { 0.300f, 0.326f, 0.036f, 0.405f, 0.370f },
                { 0.180f, 0.196f, 0.038f, 0.485f, 0.470f },
                { 0f, 0f, 0.038f, 0.515f, 0.515f }
            };
            const int sides = 12;
            shape.Grid(Rings(levels, 0, 1, sides), WIron, (_, _) => Vector3.back, true);
            shape.Grid(Rings(levels, 1, 2, sides), WBrass, (p, _) => p - CapAxis, true);
            shape.Grid(Rings(levels, 2, 6, sides), WSteel, (p, _) => p - CapAxis, true);

            // Neck guard: a flared skirt hanging round the back of the head.
            foreach (float side in new[] { 1f, -1f })
            {
                var rows = new[] { new Vector3[7], new Vector3[7] };
                for (int i = 0; i < 7; i++)
                {
                    float u = i / 3f - 1f, a = (90f + u * 78f) * Mathf.Deg2Rad;
                    var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    float rim = Mathf.Lerp(0.108f, -0.085f,
                        Mathf.SmoothStep(0f, 1f, (Mathf.Sin(a) + 1f) * 0.5f));
                    var top = new Vector3(Mathf.Cos(a) * 0.355f, 0.022f + Mathf.Sin(a) * 0.390f, rim + 0.012f);
                    rows[1][i] = top + outward * side * 0.004f;
                    rows[0][i] = top + outward * (0.075f + side * 0.004f) +
                                 new Vector3(0f, 0f, -0.14f + 0.06f * u * u); // hangs lowest at the middle
                }
                float s = side;
                shape.Grid(rows, WIron, (p, _) => new Vector3(p.x, p.y, 0.1f) * s, false);
            }
            // Nose bar and the knob on the crown.
            shape.Tube(new[]
                {
                    new Vector3(0f, -0.360f, 0.150f), new Vector3(0f, -0.392f, 0.090f),
                    new Vector3(0f, -0.372f, 0.010f), new Vector3(0f, -0.350f, -0.040f)
                },
                new[] { 0f, 0.027f, 0.027f, 0f }, 5, WSteel);
            shape.Tube(new[]
                {
                    new Vector3(0f, 0.038f, 0.49f), new Vector3(0f, 0.038f, 0.535f),
                    new Vector3(0f, 0.038f, 0.575f), new Vector3(0f, 0.038f, 0.645f)
                },
                new[] { 0f, 0.058f, 0.030f, 0f }, 6, WBrass);

            if (commander)
            {
                var radius = new[] { 0.024f, 0.060f, 0.090f, 0.105f, 0.100f, 0.080f, 0.050f, 0f };
                var path = new Vector3[radius.Length];
                for (int i = 0; i < path.Length; i++)
                    path[i] = Bezier(new Vector3(0f, 0.04f, 0.60f), new Vector3(0f, -0.06f, 0.95f),
                        new Vector3(0f, 0.30f, 1.08f), new Vector3(0f, 0.55f, 0.80f), i / (path.Length - 1f));
                shape.Tube(path, radius, 8, WFeather, 0.8f, 0.16f);
            }
            return shape.ToMesh(commander ? "Winged_Commander_Head" : "Winged_Soldier_Head");
        }

        /// <summary>A flat triangle of one colour, seen from the side <paramref name="outward"/> points to.</summary>
        static void Flat(Shape shape, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, RectInt cell)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, outward) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            var uv = new Vector2((cell.x + cell.width * 0.5f) / 256f, 1f - (cell.y + cell.height * 0.5f) / 256f);
            foreach (var p in new[] { a, b, c })
            {
                shape.t.Add(shape.v.Count);
                shape.v.Add(p);
                shape.n.Add(normal.normalized);
                shape.uv.Add(uv);
            }
        }

        /// <summary>One rounded feather from its root, cream with a dark end, seen from both sides (12 triangles).</summary>
        static void Feather(Shape shape, Vector3 root, Vector3 along, float width, Vector3 face)
        {
            var across = Vector3.Cross(face, along).normalized * width;
            // Points along the quill; the feather droops a little towards its end.
            Vector3 At(float k) => root + along * k + Vector3.down * (along.magnitude * 0.10f * k * k);
            Vector3 near = At(0.28f), far = At(0.70f), round = At(0.91f), tip = At(1.02f);
            foreach (float side in new[] { 1f, -1f })
            {
                var o = face * (side * 0.004f);
                var out1 = face * side;
                void Band(Vector3 a, float wa, Vector3 b, float wb, RectInt cell)
                {
                    Flat(shape, a - across * wa + o, b - across * wb + o, b + across * wb + o, out1, cell);
                    Flat(shape, a - across * wa + o, b + across * wb + o, a + across * wa + o, out1, cell);
                }
                Flat(shape, root + o, near - across + o, near + across + o, out1, WFeather);
                Band(near, 1f, far, 0.95f, WFeather);
                Band(far, 0.95f, round, 0.62f, WTip);
                Flat(shape, round - across * 0.62f + o, tip + o, round + across * 0.62f + o, out1, WTip);
            }
        }

        /// <summary>
        /// Both wings: a curved frame rising from the back and bending forward over the shoulders, with feathers
        /// along its outer edge. Body space: z up, +y back; <paramref name="size"/> scales about the mount.
        /// </summary>
        static void Wings(Shape shape, int feathers, int segments, int sides, float size)
        {
            var mount = new Vector3(0f, 0.50f, 0.72f);
            Vector3 Scaled(Vector3 p) => mount + (p - mount) * size;
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 Spine(float k) => Scaled(Bezier(new Vector3(x * 0.15f, 0.50f, 0.62f),
                    new Vector3(x * 0.33f, 0.66f, 1.15f), new Vector3(x * 0.42f, 0.66f, 1.72f),
                    new Vector3(x * 0.26f, 0.36f, 1.90f), k));
                var path = new Vector3[segments + 1];
                var radius = new float[segments + 1];
                for (int i = 0; i <= segments; i++)
                {
                    path[i] = Spine(i / (float)segments);
                    radius[i] = i == segments ? 0f : Mathf.Lerp(0.036f, 0.018f, i / (float)segments) * size;
                }
                shape.Tube(path, radius, sides, WWood);
                for (int i = 0; i < feathers; i++)
                {
                    float k = i / (feathers - 1f);
                    var along = new Vector3(x * Mathf.Lerp(0.85f, 0.45f, k), 0.18f, Mathf.Lerp(-0.22f, 0.80f, k))
                        .normalized * (Mathf.Lerp(0.36f, 0.50f, Mathf.Sin(k * Mathf.PI)) * size);
                    // Later feathers lie a little further back, so neighbours never share a plane.
                    var root = Spine(Mathf.Lerp(0.18f, 0.98f, k)) + new Vector3(0f, 0.006f * i, 0f);
                    // Turned up a little, so the battle camera above and behind sees their broad side.
                    Feather(shape, root, along, (feathers < 7 ? 0.128f : 0.108f) * size,
                        new Vector3(0f, 0.78f, 0.62f).normalized);
                }
            }
        }

        static Mesh SoldierWings()
        {
            var shape = new Shape();
            Wings(shape, 5, 3, 3, 1f); // 150 triangles: two hundred soldiers wear them
            return shape.ToMesh("Winged_Soldier_Back");
        }

        static Mesh CommanderWings()
        {
            var shape = new Shape();
            Wings(shape, 9, 5, 5, 1.4f);

            // The banner: a staff between the wings, a crossbar and a swallow-tailed cloth facing back.
            Vector3 foot = new(0f, 0.56f, 0.62f), top = new(0f, 0.74f, 3.00f);
            var staff = new Vector3[6];
            var radius = new[] { 0f, 0.034f, 0.030f, 0.028f, 0.025f, 0.020f };
            for (int i = 0; i < staff.Length; i++) staff[i] = Vector3.Lerp(foot, top, i / (staff.Length - 1f));
            shape.Tube(staff, radius, 6, WWood);
            shape.Tube(new[]
                {
                    top + new Vector3(0f, 0f, -0.04f), top + new Vector3(0f, 0f, 0.02f),
                    top + new Vector3(0f, 0f, 0.08f), top + new Vector3(0f, 0f, 0.19f)
                },
                new[] { 0f, 0.065f, 0.030f, 0f }, 6, WBrass);
            var bar = new[]
            {
                top + new Vector3(-0.42f, 0.01f, -0.11f), top + new Vector3(-0.34f, 0.03f, -0.07f),
                top + new Vector3(0f, 0.04f, -0.055f), top + new Vector3(0.34f, 0.03f, -0.07f),
                top + new Vector3(0.42f, 0.01f, -0.11f)
            };
            shape.Tube(bar, new[] { 0f, 0.022f, 0.022f, 0.022f, 0f }, 5, WBrass);

            const int columns = 7;
            // u across from -1 to 1, v from the bar down to the tails.
            Vector3 Cloth(float u, float v, float side)
            {
                float length = 0.56f + 0.16f * Mathf.Abs(u); // longer at the edges: two tails
                float ripple = 0.035f * Mathf.Sin(u * 4.2f + v * 3f) * v;
                return top + new Vector3(u * (0.34f - 0.02f * v), 0.06f + ripple + side * 0.006f,
                    -0.075f - v * length);
            }
            var bands = new[]
            {
                (from: 0f, to: 0.12f, cell: WCream), (from: 0.12f, to: 0.40f, cell: WWine),
                (from: 0.40f, to: 0.60f, cell: WCream), (from: 0.60f, to: 1f, cell: WWine)
            };
            foreach (float side in new[] { 1f, -1f })
            foreach (var band in bands)
            {
                var rows = new[] { new Vector3[columns], new Vector3[columns] };
                for (int c = 0; c < columns; c++)
                {
                    float u = c / (columns - 1f) * 2f - 1f;
                    rows[0][c] = Cloth(u, band.to, side);
                    rows[1][c] = Cloth(u, band.from, side);
                }
                shape.Grid(rows, band.cell, (_, _) => new Vector3(0f, side, 0f), false);
            }
            return shape.ToMesh("Winged_Commander_Back");
        }
    }
}
