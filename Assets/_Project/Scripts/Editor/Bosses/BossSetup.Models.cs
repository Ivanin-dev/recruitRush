using System.Collections.Generic;
using UnityEngine;

namespace RecruitRush.EditorTools
{
    public static partial class BossSetup
    {
        /// <summary>
        /// The boss parts, each in the space of the transform it hangs on (all built facing +Z, like the prefabs).
        /// Sizes follow the old box builds, so the hit boxes set in code still fit.
        /// </summary>
        sealed partial class BossModels
        {
            // Tank: brick red hull, darker turret front, near-black tracks (the old materials' colours).
            const string TankHull = "#6B3329", TankLight = "#8C4033", TankDark = "#2E2926", TankSteel = "#5A5550",
                TankLamp = "#FFD27A";
            // Gunship: graphite with a red stripe and a blue-glass canopy (see Glass).
            const string HeliPaint = "#3D3838", HeliDark = "#1F1F1F", HeliStripe = "#BF2E24",
                HeliSteel = "#6A6464";
            // Giant's armour: dark steel with rivets, orange glow slit.
            const string ArmorSteel = "#4A4D52", ArmorEdge = "#2C2E31", ArmorRivet = "#8A8D90";

            Mesh Take(string name, List<string> colors, int grid)
            {
                var mesh = Bake(name, colors, grid);
                tris.Clear();
                return mesh;
            }

            // ---------- Tank ----------

            /// <summary>Hull and tracks, origin on the ground at the tank's centre.</summary>
            public Mesh TankBody(List<string> colors, int grid)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 1.72f;
                    // Track: a rounded stadium seen from the side, swept across its width.
                    var rings = new List<Vector3[]>();
                    foreach (float dx in new[] { -0.46f, -0.4f, 0.4f, 0.46f })
                    {
                        float shrink = Mathf.Abs(dx) > 0.42f ? 0.06f : 0f;
                        rings.Add(Ring(V(x + dx, 0.52f, 0f), Vector3.forward, Vector3.up, 2.66f - shrink, 0.52f - shrink, 16, 3.2f));
                    }
                    Loft(TankDark, rings, 50f);
                    // Road wheels on the outer face, and a drive sprocket at the front.
                    for (int w = 0; w < 5; w++)
                    {
                        float z = -1.9f + w * 0.95f;
                        Lathe(TankSteel, V(x + s * 0.44f, 0.5f, z), Quaternion.Euler(0, 0, -90 * s), 8, 50f,
                            0.34f, 0f, 0.3f, 0.08f, 0.12f, 0.12f, 0f, 0.13f);
                    }
                    // Fender over the track.
                    SoftBox(TankHull, V(x, 1.0f, 0.05f), new Vector3(1.08f, 0.16f, 5.0f), Quaternion.identity, 0.07f, 6f, 0f, 12, true);
                }
                // Hull: a wide cushion with a sloped, lighter front plate.
                SoftBox(TankHull, V(0, 0.55f, -0.05f), new Vector3(2.75f, 0.82f, 4.9f), Quaternion.identity, 0.28f, 5f, 0.06f, 16);
                SoftBox(TankLight, V(0, 0.62f, 2.32f), new Vector3(2.55f, 0.62f, 0.5f), Quaternion.Euler(-28f, 0, 0), 0.18f, 4f, 0f, 12, true);
                // Headlights and back exhausts.
                for (int s = -1; s <= 1; s += 2)
                {
                    Lathe(TankLamp, V(s * 1.0f, 1.05f, 2.45f), Quaternion.Euler(90, 0, 0), 8, 50f, 0.16f, 0f, 0.15f, 0.08f, 0.08f, 0.15f, 0f, 0.16f);
                    Tube(TankDark, new[] { V(s * 0.75f, 1.05f, -2.3f), V(s * 0.75f, 1.12f, -2.6f) }, 0.13f, 0.15f, 8);
                }
                return Take("Boss_TankBody", colors, grid);
            }

            /// <summary>Round turret with mantlet and hatch, origin at the Turret pivot.</summary>
            public Mesh TankTurret(List<string> colors, int grid)
            {
                Lathe(TankLight, V(0, 0, 0), Quaternion.identity, 16, 50f,
                    1.18f, 0f, 1.26f, 0.2f, 1.16f, 0.6f, 0.82f, 0.88f, 0f, 0.99f);
                SoftBox(TankHull, V(0, 0.14f, 1.08f), new Vector3(1.0f, 0.62f, 0.55f), Quaternion.identity, 0.22f, 4f, 0f, 12, true);
                // Commander's hatch: a short drum with a lid.
                Lathe(TankDark, V(0.42f, 0.9f, -0.35f), Quaternion.identity, 10, 50f, 0.34f, 0f, 0.36f, 0.14f, 0.3f, 0.2f, 0f, 0.24f);
                // Side stowage boxes.
                for (int s = -1; s <= 1; s += 2)
                    SoftBox(TankHull, V(s * 1.12f, 0.28f, -0.45f), new Vector3(0.32f, 0.4f, 0.9f), Quaternion.Euler(0, 0, s * 8f), 0.1f, 4f, 0f, 10, true);
                return Take("Boss_TankTurret", colors, grid);
            }

            /// <summary>Barrel with a muzzle brake, origin at its root, pointing +Z.</summary>
            public Mesh TankBarrel(List<string> colors, int grid)
            {
                Tube(TankDark, new[] { V(0, 0, 0), V(0, 0, 2.3f) }, 0.21f, 0.18f, 10);
                Lathe(TankDark, V(0, 0, 0.05f), Quaternion.Euler(90, 0, 0), 12, 50f, 0.3f, 0f, 0.3f, 0.35f, 0f, 0.36f);
                Lathe(TankSteel, V(0, 0, 2.2f), Quaternion.Euler(90, 0, 0), 12, 50f, 0f, 0f, 0.27f, 0.02f, 0.3f, 0.2f, 0.3f, 0.42f, 0.24f, 0.5f, 0f, 0.5f);
                return Take("Boss_TankBarrel", colors, grid);
            }

            // ---------- Gunship ----------

            /// <summary>Slim attack gunship, origin at the old cabin centre (the Gunship pivot).</summary>
            public Mesh HeliBody(List<string> colors, int grid)
            {
                // Fuselage: rounded sections from the nose back to the tail boom.
                var sections = new (float z, float w, float h, float y)[]
                {
                    (2.55f, 0.08f, 0.08f, -0.25f), (2.4f, 0.32f, 0.34f, -0.22f), (2.05f, 0.55f, 0.6f, -0.16f),
                    (1.3f, 0.72f, 0.82f, -0.08f), (0.2f, 0.8f, 0.9f, 0f), (-0.9f, 0.74f, 0.8f, 0.05f),
                    (-1.6f, 0.42f, 0.42f, 0.2f), (-2.6f, 0.26f, 0.26f, 0.28f), (-4.0f, 0.17f, 0.2f, 0.36f)
                };
                var rings = new List<Vector3[]>();
                foreach (var s in sections) rings.Add(Ring(V(0, s.y, s.z), Vector3.right, Vector3.up, s.w, s.h, 14, 2.6f));
                Loft(HeliPaint, rings, 50f, true, true, p => Mathf.Abs(p.y + 0.02f) < 0.14f && p.z > -1.7f && p.z < 1.6f ? HeliStripe : HeliPaint);

                // One long cockpit canopy: blue glass with dark frames.
                Canopy(2.25f, 0.25f, 1.02f, 0.08f, 0.47f, new[] { 1.65f, 1.05f });
                // Engine humps either side of the mast.
                for (int s = -1; s <= 1; s += 2)
                {
                    SoftBox(HeliPaint, V(s * 0.48f, 0.55f, -0.55f), new Vector3(0.48f, 0.42f, 1.3f), Quaternion.identity, 0.2f, 3f, 0f, 12, true);
                    Lathe(HeliDark, V(s * 0.5f, 0.78f, -1.25f), Quaternion.Euler(-90, 0, 0), 10, 50f, 0.17f, 0f, 0.15f, 0.12f, 0.1f, 0.14f);
                }
                Lathe(HeliDark, V(0, 0.75f, 0f), Quaternion.identity, 10, 50f, 0.22f, 0f, 0.15f, 0.2f, 0.15f, 0.4f, 0.2f, 0.42f);
                // Stub wings with a rocket pod under each tip.
                for (int s = -1; s <= 1; s += 2)
                {
                    SoftBox(HeliPaint, V(s * 0.85f, -0.22f, 0.35f), new Vector3(1.15f, 0.12f, 0.72f), Quaternion.Euler(0, 0, s * -6f), 0.05f, 4f, 0f, 10, true);
                    Lathe(HeliPaint, V(s * 1.22f, -0.42f, -0.25f), Quaternion.Euler(90, 0, 0), 10, 50f,
                        0.12f, 0f, 0.24f, 0.12f, 0.25f, 0.95f, 0.18f, 1.17f, 0f, 1.2f);
                    Lathe(HeliStripe, V(s * 1.22f, -0.42f, 0.9f), Quaternion.Euler(90, 0, 0), 10, 50f, 0.255f, 0f, 0.255f, 0.12f, 0f, 0.12f);
                }
                // Chin gun under the nose (the Muzzle sits at its tip).
                Lathe(HeliDark, V(0, -0.5f, 1.95f), Quaternion.Euler(180, 0, 0), 10, 50f, 0.22f, 0f, 0.2f, 0.12f, 0.1f, 0.2f, 0f, 0.22f);
                Tube(HeliDark, new[] { V(0, -0.66f, 2.0f), V(0, -0.7f, 2.2f) }, 0.07f, 0.06f, 6);
                // Skids on short struts, curling up at the front.
                for (int s = -1; s <= 1; s += 2)
                {
                    var skid = new List<Vector3> { V(s * 0.62f, -0.95f, -0.9f) };
                    skid.AddRange(Bez(V(s * 0.62f, -0.95f, 0.9f), V(s * 0.62f, -0.95f, 1.35f), V(s * 0.62f, -0.72f, 1.4f), 4));
                    Tube(HeliDark, skid.ToArray(), 0.06f, 0.06f, 6);
                    Tube(HeliDark, new[] { V(s * 0.3f, -0.45f, 0.6f), V(s * 0.62f, -0.95f, 0.6f) }, 0.05f, 0.05f, 5);
                    Tube(HeliDark, new[] { V(s * 0.3f, -0.4f, -0.5f), V(s * 0.62f, -0.95f, -0.5f) }, 0.05f, 0.05f, 5);
                }
                // Tail: a swept fin with the red stripe and a small tail plane.
                SoftBox(HeliStripe, V(0, 0.3f, -4.15f), new Vector3(0.1f, 0.95f, 0.6f), Quaternion.Euler(-18f, 0, 0), 0.04f, 4f, 0f, 10, true);
                SoftBox(HeliPaint, V(0, 0.32f, -3.5f), new Vector3(1.1f, 0.08f, 0.4f), Quaternion.identity, 0.03f, 4f, 0f, 10, true);
                return Take("Boss_HeliBody", colors, grid);
            }

            const string Glass = "#2F4A5C", GlassShine = "#9CC3D6";

            /// <summary>
            /// A glass hood from <paramref name="zFront"/> back to <paramref name="zBack"/> rising out of the fuselage (its lower
            /// half stays inside), framed by a sill, a spine and cross arches at <paramref name="ribs"/>; a light streak on the
            /// upper left reads as a reflection.
            /// </summary>
            void Canopy(float zFront, float zBack, float peak, float baseY, float halfWidth, float[] ribs)
            {
                const int stations = 7;
                var rings = new List<Vector3[]>();
                (float ru, float rv) Size(float z)
                {
                    float u = Mathf.InverseLerp(zFront, zBack, z);
                    float s = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.75f));
                    return (halfWidth * Mathf.Max(0.12f, Mathf.Pow(s, 0.35f)), Mathf.Max(0.03f, (peak - baseY) * Mathf.Pow(s, 0.5f)));
                }
                for (int i = 0; i <= stations; i++)
                {
                    float z = Mathf.Lerp(zFront, zBack, i / (float)stations);
                    var (ru, rv) = Size(z);
                    rings.Add(Ring(V(0, baseY, z), Vector3.right, Vector3.up, ru, rv, 12, 2.2f));
                }
                Loft(Glass, rings, 55f, true, true, p =>
                {
                    float u = Mathf.InverseLerp(zFront, zBack, p.z);
                    return p.x < -0.05f && p.x > -0.3f && p.y > baseY + (peak - baseY) * 0.45f && u > 0.15f && u < 0.7f ? GlassShine : Glass;
                });
                // Frames: spine along the top, arches across, and a sill where the glass meets the body.
                var spine = new List<Vector3>();
                for (int i = 1; i < stations; i++)
                {
                    float z = Mathf.Lerp(zFront, zBack, i / (float)stations);
                    spine.Add(V(0, baseY + Size(z).rv + 0.01f, z));
                }
                Tube(HeliDark, spine.ToArray(), 0.035f, 0.035f, 4);
                foreach (float z in ribs)
                {
                    var (ru, rv) = Size(z);
                    var arch = new Vector3[7];
                    for (int k = 0; k < 7; k++)
                    {
                        float a = Mathf.Lerp(0.05f, Mathf.PI - 0.05f, k / 6f);
                        arch[k] = V(Mathf.Cos(a) * (ru + 0.015f), baseY + Mathf.Sin(a) * (rv + 0.015f), z);
                    }
                    Tube(HeliDark, arch, 0.04f, 0.04f, 4);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var sill = new List<Vector3>();
                    for (int i = 1; i < stations; i++)
                    {
                        float z = Mathf.Lerp(zFront, zBack, i / (float)stations);
                        float x = Size(z).ru * 0.97f;
                        sill.Add(V(side * x, baseY + Size(z).rv * 0.25f, z));
                    }
                    Tube(HeliDark, sill.ToArray(), 0.035f, 0.035f, 4);
                }
            }

            /// <summary>Four tapered blades with a hub, spun around Y by code.</summary>
            public Mesh HeliRotor(List<string> colors, int grid)
            {
                Lathe(HeliDark, V(0, -0.08f, 0), Quaternion.identity, 10, 50f, 0.26f, 0f, 0.28f, 0.1f, 0.18f, 0.2f, 0f, 0.24f);
                for (int i = 0; i < 4; i++)
                {
                    var q = Quaternion.Euler(0, i * 90f, 0);
                    int from = Mark();
                    var rings = new List<Vector3[]>
                    {
                        Ring(V(0, 0, 0.2f), Vector3.right, Vector3.up, 0.14f, 0.05f, 8, 2.4f),
                        Ring(V(0, 0, 1.0f), Vector3.right, Vector3.up, 0.2f, 0.045f, 8, 2.4f),
                        Ring(V(0, 0, 3.2f), Vector3.right, Vector3.up, 0.17f, 0.035f, 8, 2.4f),
                        Ring(V(0, 0, 3.45f), Vector3.right, Vector3.up, 0.09f, 0.03f, 8, 2.4f)
                    };
                    Loft(HeliDark, rings, 50f, true, true, p => p.z > 3.0f ? HeliStripe : HeliDark);
                    Move(from, Matrix4x4.Rotate(q));
                }
                return Take("Boss_HeliRotor", colors, grid);
            }

            /// <summary>Three blades in the YZ plane, spun around X by code.</summary>
            public Mesh HeliTailRotor(List<string> colors, int grid)
            {
                Lathe(HeliDark, V(-0.04f, 0, 0), Quaternion.Euler(0, 0, -90), 8, 50f, 0.1f, 0f, 0.1f, 0.08f, 0f, 0.12f);
                for (int i = 0; i < 3; i++)
                {
                    int from = Mark();
                    Tube(HeliDark, new[] { V(0, 0, 0.05f), V(0, 0, 0.7f) }, 0.08f, 0.06f, 6);
                    Move(from, Matrix4x4.Rotate(Quaternion.Euler(i * 120f, 0, 0)));
                }
                return Take("Boss_HeliTailRotor", colors, grid);
            }

            // ---------- Giant's armour (in the boss prefab's space; the setup moves each piece onto its bone) ----------

            /// <summary>Layered shoulder guard over the given side (-1 left, +1 right).</summary>
            public Mesh Pauldron(int side, List<string> colors, int grid)
            {
                for (int layer = 0; layer < 2; layer++)
                {
                    int from = Mark();
                    float r = 0.78f - layer * 0.14f;
                    Lathe(ArmorSteel, Vector3.zero, Quaternion.identity, 12, 50f,
                        r, -0.05f, r, 0f, r * 0.9f, 0.24f, r * 0.55f, 0.4f, 0f, 0.46f);
                    Lathe(ArmorEdge, V(0, -0.08f, 0), Quaternion.identity, 12, 50f, r + 0.04f, 0f, r + 0.04f, 0.08f, r, 0.09f);
                    Move(from, Matrix4x4.TRS(V(side * (0.95f + layer * 0.14f), 2.42f - layer * 0.3f, -0.08f),
                        Quaternion.Euler(0, 0, side * -(22f + layer * 16f)), new Vector3(1f, 0.8f, 0.95f)));
                }
                // Three rivets on the top plate.
                for (int i = -1; i <= 1; i++)
                    Lathe(ArmorRivet, V(side * 1.05f, 2.8f, -0.08f + i * 0.26f), Quaternion.Euler(0, 0, side * -22f), 6, 50f,
                        0.06f, 0f, 0.04f, 0.04f, 0f, 0.05f);
                return Take(side < 0 ? "Boss_GiantPauldronL" : "Boss_GiantPauldronR", colors, grid);
            }

            /// <summary>Curved breastplate over the chest, with a rim and two rivet rows.</summary>
            public Mesh Breastplate(Vector3 centre, float width, float height, List<string> colors, int grid)
            {
                var rings = new List<Vector3[]>();
                // Built as a shallow shell: rings across the chest, from the bottom edge up.
                int rows = 6;
                for (int i = 0; i <= rows; i++)
                {
                    float t = i / (float)rows;
                    float y = centre.y + (t - 0.5f) * height;
                    float w = width * (0.5f + 0.5f * Mathf.Sin(Mathf.Lerp(0.55f, 2.2f, t))) * 0.5f;
                    float bulge = 0.12f + 0.1f * Mathf.Sin(t * Mathf.PI);
                    var r = new Vector3[10];
                    for (int j = 0; j < 10; j++)
                    {
                        float a = Mathf.Lerp(-1.2f, 1.2f, j / 9f);
                        r[j] = V(centre.x + Mathf.Sin(a) * w, y, centre.z + Mathf.Cos(a) * bulge);
                    }
                    rings.Add(r);
                }
                // Open shell: two-sided quads, so no back face is missing from any angle.
                surf++;
                for (int i = 0; i + 1 < rings.Count; i++)
                    for (int j = 0; j + 1 < 10; j++)
                    {
                        Vector3 a = rings[i][j], b = rings[i][j + 1], c = rings[i + 1][j + 1], d = rings[i + 1][j];
                        var outward = ((a + c) * 0.5f - V(centre.x, (a.y + c.y) * 0.5f, centre.z - 0.6f)).normalized;
                        string col = i == 0 || i == rows - 1 || j == 0 || j == 8 ? ArmorEdge : ArmorSteel;
                        Tri(col, a, b, c, outward, 50f); Tri(col, a, c, d, outward, 50f);
                        Tri(col, a, c, b, -outward, -1f); Tri(col, a, d, c, -outward, -1f);
                    }
                for (int i = 1; i < rows; i += 2)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var p = rings[i][s < 0 ? 1 : 8];
                        Lathe(ArmorRivet, p + V(0, 0, 0.01f), Quaternion.Euler(90, 0, 0), 6, 50f, 0.05f, 0f, 0.035f, 0.035f, 0f, 0.045f);
                    }
                return Take("Boss_GiantBreastplate", colors, grid);
            }

            /// <summary>Steel crest over the helmet, front to back, so the giant's head reads from above.</summary>
            public Mesh Crest(Vector3 top, List<string> colors, int grid)
            {
                var path = Bez(top + V(0, -0.32f, 0.5f), top + V(0, 0.2f, 0.05f), top + V(0, -0.38f, -0.6f), 8);
                var rings = new List<Vector3[]>();
                for (int i = 0; i < path.Length; i++)
                {
                    float t = i / (float)(path.Length - 1), w = 0.1f + 0.08f * Mathf.Sin(t * Mathf.PI);
                    var d = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                    var up = Vector3.Cross(Vector3.right, d).normalized;
                    rings.Add(Ring(path[i] + up * 0.1f, Vector3.right, up, w, 0.22f, 8, 2.6f));
                }
                Loft(ArmorSteel, rings, 50f, true, true, p => p.y > top.y + 0.05f ? ArmorEdge : ArmorSteel);
                return Take("Boss_GiantCrest", colors, grid);
            }

            /// <summary>Two glowing discs over the gas-mask lenses (lit by the visor material).</summary>
            public Mesh Eyes(Vector3 left, Vector3 right, float radius)
            {
                foreach (var c in new[] { left, right })
                    Lathe("#FFFFFF", c, Quaternion.Euler(90, 0, 0), 10, 50f, radius, 0f, radius * 0.8f, 0.03f, 0f, 0.045f);
                var mesh = Bake("Boss_GiantEyes", new List<string> { "#FFFFFF" }, 1);
                tris.Clear();
                return mesh;
            }
        }
    }
}
