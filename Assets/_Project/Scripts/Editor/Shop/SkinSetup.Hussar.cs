using System;
using UnityEditor;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    /// <summary>
    /// Hussar: teal dolman with cream frogging; soldiers wear a low shako with a teal crown and a pelisse over the
    /// left shoulder, the commander a fur cap with a teal bag and a long ivory cloak.
    /// </summary>
    public static partial class SkinSetup
    {
        [MenuItem("Recruit Rush/Shop/Skins/Build Hussar")]
        public static void BuildHussar()
        {
            var def = StartBuild("Skin_Hussar");
            if (!def) return;
            var parts = Parts();
            var texture = HussarAtlas(parts.body, Textures + "/T_Skin_Hussar.png");
            var material = SkinMaterial(Materials + "/M_Skin_Hussar.mat", texture);

            def.material = material;
            def.soldier = new SkinDef.Look
            {
                head = Save(Shako(parts.head), "Hussar_Soldier_Head"),
                back = Save(Pelisse(), "Hussar_Soldier_Back")
            };
            def.commander = new SkinDef.Look
            {
                head = Save(Busby(parts.head), "Hussar_Commander_Head"),
                back = Save(Cloak(), "Hussar_Commander_Back")
            };
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Debug.Log("[SHOP] Hussar built.");
        }

        // Rectangles of the new geometry's colours in the Hussar atlas (256-px units from the top left).
        static readonly RectInt HFelt = new(200, 164, 24, 28);
        static readonly RectInt HFur = new(226, 164, 26, 28);
        static readonly RectInt HBrass = new(200, 196, 12, 12);
        static readonly RectInt HWhite = new(214, 196, 38, 12);
        static readonly RectInt HTeal = new(200, 210, 12, 12);
        static readonly RectInt HIvory = new(214, 210, 38, 16);
        static readonly RectInt HDeep = new(200, 228, 12, 12);
        static readonly RectInt HTrim = new(214, 228, 18, 12);
        static readonly RectInt HLeather = new(234, 228, 18, 12);

        static readonly Color32 Teal = Hex(0x0F7F7A), DeepTeal = Hex(0x0A474F), Cord = Hex(0xEDE3C8);
        static readonly Color32 Navy = Hex(0x1C2A35), HBoot = Hex(0x16151A);

        static Texture2D HussarAtlas(Mesh body, string path)
        {
            var px = LoadAtlas();
            // Coat: the pack's straps and belt disappear under the dolman; the buttons stay.
            Repaint(px, new RectInt(0, 81, 81, 84), (c, x, y) =>
            {
                if (IsSkin(c)) return c;
                if (x >= 72 && c.r >= 135) return Hex(0x8D7743);
                if (x < 37 || c.r >= 135) return Teal;
                return Shade(Teal, Mathf.Min(1.18f, Lum(c) / 81f));
            });
            Repaint(px, new RectInt(81, 94, 14, 13), (c, x, y) => IsSkin(c) ? c : Shade(Teal, 0.92f)); // sleeves
            Repaint(px, new RectInt(81, 107, 14, 13), (c, x, y) => Navy);
            Repaint(px, new RectInt(81, 120, 14, 13), (c, x, y) => HBoot);
            Repaint(px, new RectInt(81, 133, 14, 15), (c, x, y) => Shade(HBoot, Lum(c) / 85f)); // tall boots
            Repaint(px, new RectInt(95, 81, 29, 27), (c, x, y) => c.r < 90 ? c : Shade(DeepTeal, c.r >= 170 ? 1.12f : 1f));
            Repaint(px, new RectInt(95, 108, 29, 18), (c, x, y) => c.r < 90 ? c : Shade(Hex(0x1E1A20), Lum(c) / 125f));

            // Frogging: four cords across the chest, shorter towards the waist, each ending in a knot.
            PaintTorso(px, body, false, Cord, (at, _) =>
            {
                float inside = 0.03f - Mathf.Abs(at.z - 0.55f); // sash
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.915f - i * 0.087f, half = 0.235f - i * 0.026f;
                    inside = Mathf.Max(inside, Mathf.Min(0.019f - Mathf.Abs(at.z - z), half - Mathf.Abs(at.x)));
                    inside = Mathf.Max(inside, 0.031f - Vector2.Distance(new Vector2(Mathf.Abs(at.x), at.z),
                        new Vector2(half, z)));
                }
                return inside;
            });
            // Two seams curving from the shoulders to the waist, and the sash.
            PaintTorso(px, body, true, Cord, (at, panel) =>
            {
                float up = Mathf.Clamp01((at.z - 0.57f) / 0.42f);
                float seam = 0.02f - Mathf.Abs(Mathf.Abs(at.x) - (0.05f + 0.19f * up * up));
                return panel ? Mathf.Max(seam, 0.032f - Mathf.Abs(at.z - 0.55f)) : seam;
            });

            // Colours of the new meshes.
            Fill(px, new RectInt(196, 160, 60, 96), Hex(0x17151A));
            Fill(px, HFelt, (u, v, x, y) => Color.Lerp(Hex(0x131217), Hex(0x26242C), 1f - v));
            Fill(px, HFur, (u, v, x, y) =>
            {
                var c = Color.Lerp(Hex(0x2A1B12), Hex(0x6A4A31), Mathf.SmoothStep(0f, 1f, 1f - v));
                return c * (1f + (Noise(u * 22f, v * 8f, 22) - 0.5f) * 0.42f);
            });
            Fill(px, HBrass, Hex(0x8D7743));
            Fill(px, HWhite, (u, v, x, y) => Color.Lerp(Hex(0xFBF7EA), Hex(0xD8D0BA), v));
            Fill(px, HTeal, Teal);
            Fill(px, HIvory, (u, v, x, y) => Color.Lerp(Hex(0xEEE7D4), Hex(0xCFC5AC), v));
            Fill(px, HDeep, DeepTeal);
            Fill(px, HTrim, (u, v, x, y) =>
                (Color)Hex(0xD6CBB2) * (1f + (Noise(u * 16f, v * 5f, 16) - 0.5f) * 0.3f));
            Fill(px, HLeather, Hex(0x1B1A1F));
            return SaveAtlas(px, path);
        }

        /// <summary>Rings of a cap: half width, half depth, centre (y), height at the front and at the back.</summary>
        static Vector3[][] Rings(float[,] levels, int from, int to, int sides = CapSides)
        {
            var rows = new Vector3[to - from + 1][];
            for (int r = from; r <= to; r++)
            {
                var ring = rows[r - from] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = Mathf.PI * 0.5f + s * Mathf.PI * 2f / sides; // the seam is at the back
                    float back = (Mathf.Sin(a) + 1f) * 0.5f;
                    ring[s] = new Vector3(Mathf.Cos(a) * levels[r, 0], levels[r, 2] + Mathf.Sin(a) * levels[r, 1],
                        Mathf.Lerp(levels[r, 3], levels[r, 4], Mathf.SmoothStep(0f, 1f, back)));
                }
            }
            return rows;
        }

        static readonly Vector3 CapAxis = new(0f, 0.04f, 0.18f);

        /// <summary>Face plus the soldier's shako. Head space: z up, -y front.</summary>
        static Mesh Shako(Mesh pack)
        {
            var shape = Face(pack);
            float[,] levels =
            {
                { 0.268f, 0.305f, 0.021f, 0.100f, -0.100f },
                { 0.356f, 0.388f, 0.021f, 0.118f, -0.092f }, // wide over the face's corners, high clear of the eyes
                { 0.358f, 0.390f, 0.026f, 0.215f, 0.070f },
                { 0.374f, 0.404f, 0.032f, 0.365f, 0.325f },
                { 0.384f, 0.413f, 0.035f, 0.455f, 0.420f }, // cream band
                { 0.322f, 0.346f, 0.036f, 0.482f, 0.449f },
                { 0f, 0f, 0.037f, 0.474f, 0.474f } // one point in the middle of the crown
            };
            // Black felt walls, a cream band and the teal crown the battle camera sees most.
            const int sides = 12; // fewer than a commander's cap: two hundred of these can be on screen
            shape.Grid(Rings(levels, 0, 3, sides), HFelt, (p, r) => r == 0 ? Vector3.back : p - CapAxis, true);
            shape.Grid(Rings(levels, 3, 4, sides), HTrim, (p, _) => p - CapAxis, true);
            shape.Grid(Rings(levels, 4, 6, sides), HTeal, (p, _) => p - CapAxis, true);

            // The peak: a leather tongue from the front of the rim, seen from above and from below.
            foreach (float side in new[] { 1f, -1f })
            {
                var rows = new[] { new Vector3[5], new Vector3[5] };
                for (int i = 0; i < 5; i++)
                {
                    float u = i / 2f - 1f, a = (-90f + u * 58f) * Mathf.Deg2Rad;
                    var root = new Vector3(Mathf.Cos(a) * 0.356f, 0.021f + Mathf.Sin(a) * 0.388f,
                        0.121f - 0.075f * u * u + side * 0.006f);
                    rows[0][i] = root;
                    rows[1][i] = root + new Vector3(u * 0.012f, -0.095f * (1f - 0.8f * u * u), -0.008f);
                }
                shape.Grid(rows, HLeather, (_, _) => new Vector3(0f, 0f, side), false);
            }

            shape.Tube(new[]
                {
                    new Vector3(0f, -0.338f, 0.385f), new Vector3(0f, -0.372f, 0.385f), new Vector3(0f, -0.392f, 0.385f)
                },
                new[] { 0f, 0.052f, 0f }, 6, HBrass);

            // Plume standing at the front of the crown.
            var radius = new[] { 0.022f, 0.055f, 0.078f, 0.086f, 0.078f, 0.052f, 0f };
            var path = new Vector3[radius.Length];
            for (int i = 0; i < path.Length; i++)
                path[i] = Bezier(new Vector3(0f, -0.305f, 0.45f), new Vector3(0f, -0.37f, 0.66f),
                    new Vector3(0f, -0.33f, 0.82f), new Vector3(0f, -0.21f, 0.86f), i / (path.Length - 1f));
            shape.Tube(path, radius, 6, HWhite, 0.9f, 0.14f);

            ChinChain(shape, HBrass);
            return shape.ToMesh("Hussar_Soldier_Head");
        }

        /// <summary>Face plus the commander's fur cap, its hanging teal bag and a tall plume.</summary>
        static Mesh Busby(Mesh pack)
        {
            var shape = Face(pack);
            float[,] levels =
            {
                { 0.268f, 0.305f, 0.021f, 0.096f, -0.100f },
                { 0.348f, 0.382f, 0.021f, 0.112f, -0.095f },
                { 0.390f, 0.424f, 0.030f, 0.200f, 0.055f },
                { 0.402f, 0.436f, 0.040f, 0.320f, 0.270f },
                { 0.362f, 0.392f, 0.050f, 0.445f, 0.415f },
                { 0.240f, 0.260f, 0.056f, 0.515f, 0.492f },
                { 0f, 0f, 0.057f, 0.526f, 0.526f }
            };
            shape.Grid(Rings(levels, 0, 6), HFur, (p, r) => r == 0 ? Vector3.back : p - CapAxis, true);

            // The bag falls from the crown down the right side.
            var bagRadius = new[] { 0.07f, 0.15f, 0.175f, 0.16f, 0.12f, 0f };
            var bag = new Vector3[bagRadius.Length];
            for (int i = 0; i < bag.Length; i++)
                bag[i] = Bezier(new Vector3(0.02f, 0.10f, 0.515f), new Vector3(0.36f, 0.14f, 0.61f),
                    new Vector3(0.47f, 0.18f, 0.38f), new Vector3(0.43f, 0.21f, 0.04f), i / (bag.Length - 1f));
            shape.Tube(bag, bagRadius, 8, HTeal, 0.36f);

            shape.Tube(new[]
                {
                    new Vector3(-0.10f, -0.350f, 0.34f), new Vector3(-0.108f, -0.395f, 0.34f),
                    new Vector3(-0.112f, -0.420f, 0.34f)
                },
                new[] { 0f, 0.062f, 0f }, 8, HBrass);
            var radius = new[] { 0.026f, 0.065f, 0.098f, 0.116f, 0.120f, 0.108f, 0.084f, 0.052f, 0f };
            var path = new Vector3[radius.Length];
            for (int i = 0; i < path.Length; i++)
                path[i] = Bezier(new Vector3(-0.11f, -0.37f, 0.40f), new Vector3(-0.17f, -0.50f, 0.82f),
                    new Vector3(-0.17f, -0.36f, 1.10f), new Vector3(-0.12f, -0.10f, 1.12f), i / (path.Length - 1f));
            shape.Tube(path, radius, 10, HWhite, 0.85f, 0.16f);

            ChinChain(shape, HBrass);
            return shape.ToMesh("Hussar_Commander_Head");
        }

        /// <summary>
        /// The short fur-edged jacket slung over the left shoulder. Body space: z up, +y back, -x left.
        /// </summary>
        static Mesh Pelisse()
        {
            var shape = new Shape();
            // u runs from the inner edge to the outer one, v from the shoulder down.
            Vector3 Cloth(float u, float v, float side)
            {
                Vector3 top = Vector3.Lerp(new Vector3(0.05f, 0.43f, 1.005f), new Vector3(-0.37f, 0.25f, 0.975f), u);
                top.y += 0.07f * Mathf.Sin(u * Mathf.PI);
                Vector3 bottom = Vector3.Lerp(new Vector3(0.12f, 0.555f, 0.60f), new Vector3(-0.47f, 0.39f, 0.46f), u);
                bottom.y += 0.07f * Mathf.Sin(u * Mathf.PI);
                var p = Vector3.Lerp(top, bottom, v);
                p.y += 0.05f * Mathf.Sin(v * Mathf.PI) + side * 0.007f;
                return p;
            }
            var bands = new[]
            {
                (from: 0f, to: 0.52f, cell: HDeep), (from: 0.52f, to: 0.61f, cell: HTrim),
                (from: 0.61f, to: 1f, cell: HDeep)
            };
            foreach (float side in new[] { 1f, -1f })
            foreach (var band in bands)
            {
                var rows = new[] { new Vector3[5], new Vector3[5] };
                for (int c = 0; c < 5; c++)
                {
                    rows[0][c] = Cloth(c / 4f, band.from, side);
                    rows[1][c] = Cloth(c / 4f, band.to, side);
                }
                shape.Grid(rows, band.cell, (_, _) => new Vector3(0f, side, 0f), false);
            }
            // Fur along the hem and round the collar.
            var hem = new[]
            {
                Cloth(0f, 0.9f, 0f), Cloth(0f, 1f, 0f), Cloth(0.25f, 1f, 0f), Cloth(0.5f, 1f, 0f),
                Cloth(0.75f, 1f, 0f), Cloth(1f, 1f, 0f), Cloth(1f, 0.8f, 0f)
            };
            shape.Tube(hem, new[] { 0f, 0.048f, 0.050f, 0.050f, 0.050f, 0.044f, 0f }, 5, HTrim);
            shape.Tube(new[] { Cloth(0f, 0.02f, 0f), Cloth(0.3f, 0.03f, 0f), Cloth(0.7f, 0.03f, 0f), Cloth(1f, 0.02f, 0f) },
                new[] { 0f, 0.045f, 0.045f, 0f }, 5, HTrim);
            // An empty sleeve swinging from the outer shoulder is what tells it from a pack.
            shape.Tube(new[]
                {
                    new Vector3(-0.30f, 0.30f, 0.97f), new Vector3(-0.50f, 0.36f, 0.76f),
                    new Vector3(-0.59f, 0.39f, 0.50f), new Vector3(-0.61f, 0.39f, 0.30f)
                },
                new[] { 0f, 0.085f, 0.068f, 0f }, 6, HDeep, 0.7f);
            return shape.ToMesh("Hussar_Soldier_Back");
        }

        /// <summary>The commander's long cloak with a fur collar. Body space: z up, +y back.</summary>
        static Mesh Cloak()
        {
            var shape = new Shape();
            const int columns = 11;
            // u runs across from -1 to 1, v from the shoulders to the hem.
            Vector3 Cloth(float u, float v, float side)
            {
                // Out over the pack right under the collar, then a gentle flare.
                float depth = v < 0.14f
                    ? Mathf.Lerp(0.27f, 0.53f, Mathf.Sin(v / 0.14f * Mathf.PI * 0.5f))
                    : Mathf.Lerp(0.53f, 0.70f, (v - 0.14f) / 0.86f);
                float half = 0.35f + 0.27f * v;
                float folds = 0.05f * Mathf.Sin(u * 9.5f) * Mathf.Clamp01(v * 1.6f - 0.15f);
                return new Vector3(u * half,
                    depth - (0.09f + 0.04f * v) * u * u + folds + side * 0.008f,
                    Mathf.Lerp(1.02f, 0.16f, v) - 0.03f * u * u * (1f - v) + 0.025f * Mathf.Sin(u * 7f) * v * v);
            }
            void Sheet(float from, float to, int rows, float side, RectInt cell)
            {
                var grid = new Vector3[rows][];
                for (int r = 0; r < rows; r++)
                {
                    grid[r] = new Vector3[columns];
                    float v = Mathf.Lerp(from, to, r / (rows - 1f));
                    for (int c = 0; c < columns; c++) grid[r][c] = Cloth(c / (columns - 1f) * 2f - 1f, v, side);
                }
                // Row 0 of a grid takes the bottom of its colour cell, so the hem comes out darker.
                Array.Reverse(grid);
                shape.Grid(grid, cell, (_, _) => new Vector3(0f, side, 0f), false);
            }
            Sheet(0f, 0.14f, 3, 1f, HIvory);
            Sheet(0.14f, 0.85f, 6, 1f, HIvory);
            Sheet(0.85f, 1f, 2, 1f, HTeal);
            Sheet(0f, 0.14f, 3, -1f, HDeep);
            Sheet(0.14f, 1f, 6, -1f, HDeep);

            var collar = new Vector3[columns];
            var radius = new float[columns];
            for (int c = 0; c < columns; c++)
            {
                float u = c / (columns - 1f) * 2f - 1f;
                collar[c] = Cloth(u * 1.02f, 0.015f, 0f) + new Vector3(0f, 0.015f, 0.01f);
                radius[c] = c == 0 || c == columns - 1 ? 0f : Mathf.Lerp(0.085f, 0.055f, u * u);
            }
            shape.Tube(collar, radius, 7, HFur);
            return shape.ToMesh("Hussar_Commander_Back");
        }
    }
}
